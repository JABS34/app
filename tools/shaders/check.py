"""
Reads the shaders of the game with a real compiler, outside Unity:

    python tools/shaders/check.py          needs the `slangpy` module

It finds typing mistakes, wrong types and missing names. It does not prove that they work in Unity,
because the engine functions are replaced by the declarations of unity_stub.hlsl.
"""
import glob
import os
import re
import sys

import slangpy as spy

HERE = os.path.dirname(os.path.abspath(__file__))
SHADERS = os.path.normpath(os.path.join(HERE, "../../BERNEOXGame/Assets/Shaders"))


def read(name):
    with open(os.path.join(SHADERS, name), encoding="utf-8") as source:
        return source.read()


def expand(code):
    """Joins our own includes and swaps the ones of the engine for the stub, once each."""
    seen = set()

    def one(match):
        name = match.group(1)
        if name.startswith("Packages/"):
            name = os.path.join(HERE, "unity_stub.hlsl")
        if name in seen:
            return ""
        seen.add(name)
        return expand_file(name)

    def expand_file(name):
        with open(name if os.path.isabs(name) else os.path.join(SHADERS, name), encoding="utf-8") as source:
            return re.sub(r'#include "([^"]+)"', one, source.read())

    return re.sub(r'#include "([^"]+)"', one, code)


def variants(code):
    """Every keyword off, each one on, and all the first choices together."""
    sets = [m.split() for m in re.findall(r"#pragma (?:multi_compile|shader_feature_local)(?:_fragment)? ((?:_|\w+)(?: \w+)*)", code)]
    words = [w for group in sets for w in group if w != "_"]
    together = [next(w for w in group if w != "_") for group in sets]
    return [[]] + [[w] for w in words] + [together]


def main():
    spy.Logger.get().level = spy.LogLevel.error
    device = spy.create_device(spy.DeviceType.cpu)
    checked = 0
    for path in sorted(glob.glob(os.path.join(SHADERS, "*.shader"))):
        name = os.path.basename(path)
        text = read(name)
        # The mistakes that only the engine would see in the wrapper: unbalanced blocks.
        assert text.count("{") == text.count("}") and text.count("(") == text.count(")"), name + ": llaves o paréntesis sin cerrar"
        assert text.count("HLSLPROGRAM") + text.count("HLSLINCLUDE") == text.count("ENDHLSL"), name + ": bloque HLSL sin cerrar"
        # A property that no program reads, or the other way round, is a silent mistake.
        properties = set(re.findall(r"^\s*(?:\[[^\]]*\]\s*)*(_\w+) \(\"", text, re.M))
        shared = "\n".join(re.findall(r"HLSLINCLUDE(.*?)ENDHLSL", text, re.S))
        buffers = set(re.findall(r"^\s*(?:float|half)4? (_\w+);", "\n".join(re.findall(r"CBUFFER_START.*?CBUFFER_END", text, re.S)), re.M))
        textures = set(re.findall(r"TEXTURE2D\((_\w+)\)", text))
        missing = {p for p in buffers | textures if not p.endswith("_ST")} ^ properties
        assert not missing, f"{name}: propiedades sin pareja {missing}"
        for block in re.findall(r"HLSLPROGRAM(.*?)ENDHLSL", text, re.S):
            code = expand(shared + "\n" + block)
            vertex, fragment = (re.search(rf"#pragma {stage} (\w+)", code).group(1) for stage in ("vertex", "fragment"))
            for keywords in variants(block):
                source = "".join(f"#define {k} 1\n" for k in keywords) + re.sub(r"^\s*#pragma.*$", "", code, flags=re.M)
                source = re.sub(rf"\b((?:\w+) {vertex}\()", r'[shader("vertex")] \1', source)
                source = re.sub(rf"\b((?:\w+) {fragment}\()", r'[shader("fragment")] \1', source)
                module = device.load_module_from_source(f"check{checked}", source)
                device.link_program([module], [module.entry_point(vertex), module.entry_point(fragment)])
                checked += 1
        print("bien:", name)
    print(checked, "programas leídos sin errores")


if __name__ == "__main__":
    sys.exit(main())
