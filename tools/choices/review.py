"""Checks the dilemmas of ¿Qué prefieres?, writes the list to review and records who approved them.

    python3 tools/choices/review.py                          check and write docs/juegos/DECISIONES_QUE_PREFIERES.md
    python3 tools/choices/review.py approve "Name" 1-20 25   also mark those numbers as reviewed today
    python3 tools/choices/review.py approve "Name" all       also mark every dilemma

Only reviewed dilemmas reach a release build. After changing one, empty its reviewer.
"""
import datetime
import json
import pathlib
import re
import sys

ROOT = pathlib.Path(__file__).resolve().parents[2]
BANK = ROOT / "BERNEOXGame/Assets/Resources/BERNEOX/Choices/dilemmas.json"
LIST = ROOT / "docs/juegos/DECISIONES_QUE_PREFIERES.md"
CATEGORIES = {"superpoderes": "Superpoderes", "viajes": "Viajes", "comida": "Comida", "imposibles": "Imposibles", "vida": "Vida diaria"}
# The longest option that fits on a short phone with large text. The choices session of the playtest draws it.
LONGEST = 44
# The same figure as ChoicesDraw.Enough in the game.
NEEDED = 150
# The specification leaves these subjects out. A word here only asks for a second look.
SUSPICIOUS = re.compile(r"\b(matar|morir|muert|sangre|arma|guerra|sexo|besar|desnud|alcohol|cerveza|vino|fumar|droga|dios|iglesia|rezar|votar|partido político|presidente|gord|fe[oa]s?\b|tont)", re.I)


def faults(dilemmas):
    ids = [d["id"] for d in dilemmas]
    pairs = [frozenset((d["first"].casefold(), d["second"].casefold())) for d in dilemmas]
    for d, pair in zip(dilemmas, pairs):
        if ids.count(d["id"]) > 1: yield f"{d['id']}: repeated id"
        if pairs.count(pair) > 1 or len(pair) < 2: yield f"{d['id']}: repeated options"
        if d["category"] not in CATEGORIES: yield f"{d['id']}: unknown category"
        if bool(d["reviewer"]) != bool(d["reviewedOn"]): yield f"{d['id']}: half reviewed"
        for option in (d["first"], d["second"]):
            if not option or option != option.strip() or option.endswith("."): yield f"{d['id']}: badly written «{option}»"
            if len(option) > LONGEST: yield f"{d['id']}: option of {len(option)} characters, at most {LONGEST}"
            if SUSPICIOUS.search(option): yield f"{d['id']}: subject to check in «{option}»"


def numbers(words, count):
    if words == ["all"]: return set(range(1, count + 1))
    chosen = set()
    for word in words:
        first, _, last = word.partition("-")
        chosen |= set(range(int(first), int(last or first) + 1))
    if not chosen or min(chosen) < 1 or max(chosen) > count: sys.exit(f"Numbers go from 1 to {count}")
    return chosen


def write_list(dilemmas):
    done = sum(bool(d["reviewer"]) for d in dilemmas)
    lines = [
        "# Decisiones de ¿Qué prefieres?", "",
        "Lista creada por `tools/choices/review.py`: los cambios se hacen en `dilemmas.json`, no aquí.", "",
        f"Revisadas: {done} de {len(dilemmas)}. Las que faltan solo aparecen en versiones de desarrollo.", "",
        "Al revisar, comprueba que las dos opciones son apetecibles, que se entienden desde los 13 años y que no molestan a nadie.",
    ]
    for category, name in CATEGORIES.items():
        lines += ["", f"## {name}", "", "| N.º | Una opción | La otra | Revisión |", "| --- | --- | --- | --- |"]
        for number, d in enumerate(dilemmas, 1):
            if d["category"] == category:
                lines.append(f"| {number} | {d['first']} | {d['second']} | {d['reviewer'] + ', ' + d['reviewedOn'] if d['reviewer'] else 'Sin revisar'} |")
    LIST.write_text("\n".join(lines) + "\n", encoding="utf-8")


def main(words):
    dilemmas = json.loads(BANK.read_text(encoding="utf-8"))["dilemmas"]
    if words:
        if words[0] != "approve" or len(words) < 3: sys.exit(__doc__)
        for number in numbers(words[2:], len(dilemmas)):
            dilemmas[number - 1].update(reviewer=words[1], reviewedOn=datetime.date.today().isoformat())
    found = list(faults(dilemmas))
    if found: sys.exit("\n".join(found))
    if words:
        rows = ",\n".join("  " + json.dumps(d, ensure_ascii=False) for d in dilemmas)
        BANK.write_text('{"dilemmas": [\n' + rows + "\n]}\n", encoding="utf-8")
    write_list(dilemmas)
    reviewed = sum(bool(d["reviewer"]) for d in dilemmas)
    print(f"{len(dilemmas)} dilemmas, {reviewed} reviewed; a release build", "includes the game" if reviewed >= NEEDED else "keeps the game as planned")


if __name__ == "__main__":
    main(sys.argv[1:])
