"""Reads the shaders of BERNEOX with a real compiler, without Unity.

    python tools/shaders/check.py [path to glslang]

It finds what is badly written: names that do not exist, types that do not match, a missing sign. It does not say how
they look, how fast they are, or whether Unity accepts the rest of the file: for that they have to be opened in Unity.
glslang comes in the Ubuntu package glslang-tools.
"""
import glob
import os
import re
import shutil
import subprocess
import sys
import tempfile

HERE = os.path.dirname(os.path.abspath(__file__))
SHADERS = os.path.normpath(os.path.join(HERE, "../../BERNEOXGame/Assets/Shaders"))


def main():
    compiler = sys.argv[1] if len(sys.argv) > 1 else shutil.which("glslang") or shutil.which("glslangValidator")
    if not compiler:
        sys.exit("glslang is missing: apt-get install glslang-tools")
    faults = programs = 0
    with tempfile.TemporaryDirectory() as folder:
        for path in sorted(glob.glob(os.path.join(SHADERS, "*.shader"))):
            text = open(path, encoding="utf-8").read()
            shared = "\n".join(re.findall(r"HLSLINCLUDE(.*?)ENDHLSL", text, re.S))
            for number, body in enumerate(re.findall(r"HLSLPROGRAM(.*?)ENDHLSL", text, re.S)):
                # Every keyword of a line of variants is tried once, all of the first ones and all of the last ones.
                variants = [line.split()[2:] for line in re.findall(r"#pragma ((?:multi_compile|shader_feature)\w* .*)", "\n".join(re.sub(r"#pragma (\w+)", r"#pragma \1 _", line) for line in body.split("\n")))]
                sets = [[], [names[-1] for names in variants if names and names[-1] != "_"]]
                for stage, kind in (("vertex", "vert"), ("fragment", "frag")):
                    entry = re.search(r"#pragma " + stage + r" (\w+)", body).group(1)
                    for keywords in sets:
                        source = "\n".join("#define %s 1" % k for k in keywords) + "\n" + open(os.path.join(HERE, "urp.hlsl"), encoding="utf-8").read() + shared + body
                        source = re.sub(r"#include \"Packages/.*", "", source)
                        source = re.sub(r"#include \"(\w+\.hlsl)\"", lambda m: open(os.path.join(SHADERS, m.group(1)), encoding="utf-8").read(), source)
                        source = re.sub(r"#pragma .*", "", source)
                        file = os.path.join(folder, "program." + kind)
                        open(file, "w", encoding="utf-8").write(source)
                        done = subprocess.run([compiler, "-D", "-V", "--auto-map-bindings", "--auto-map-locations", "-S", kind, "-e", entry, "-o", os.path.join(folder, "out.spv"), file], capture_output=True, text=True)
                        programs += 1
                        if done.returncode:
                            faults += 1
                            lines = source.split("\n")
                            print("%s, program %d, %s %s" % (os.path.basename(path), number, entry, " ".join(keywords)))
                            for error in re.findall(r"ERROR: .*", done.stdout)[:4]:
                                at = re.search(r":(\d+):", error)
                                print("   ", error.split(":", 2)[-1].strip(), "|", lines[int(at.group(1)) - 1].strip()[:140] if at else "")
    print("%d programs, %d faults" % (programs, faults))
    sys.exit(1 if faults else 0)


main()
