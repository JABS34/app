"""Checks the questions of Trivia, writes the list to review and records who approved them.

    python3 tools/trivia/review.py                          check and write docs/juegos/PREGUNTAS_TRIVIA.md
    python3 tools/trivia/review.py approve "Name" 1-20 25   also mark those numbers as reviewed today
    python3 tools/trivia/review.py approve "Name" all       also mark every question

Only reviewed questions reach a release build. After changing a question, empty its reviewer.
"""
import datetime
import json
import pathlib
import sys

ROOT = pathlib.Path(__file__).resolve().parents[2]
BANK = ROOT / "BERNEOXGame/Assets/Resources/BERNEOX/Trivia/questions.json"
LIST = ROOT / "docs/juegos/PREGUNTAS_TRIVIA.md"
CATEGORIES = {
    "cultura": "Cultura general", "tecnologia": "Tecnología", "ciencia": "Ciencia", "historia": "Historia",
    "entretenimiento": "Entretenimiento", "videojuegos": "Videojuegos", "deportes": "Deportes",
}
DIFFICULTIES = {1: "fácil", 2: "media", 3: "difícil"}
# The longest texts that fit on a short phone with large text. The trivia session of the playtest draws them.
LIMITS = {"question": 90, "answer": 28, "explanation": 110}
# Three games in a row without repeating: the same figures as TriviaDraw in the game.
NEEDED = {1: 12, 2: 12, 3: 6}


def faults(questions):
    ids = [q["id"] for q in questions]
    texts = [q["question"].casefold() for q in questions]
    for q in questions:
        def bad(what):
            return f"{q['id']}: {what}"
        if ids.count(q["id"]) > 1: yield bad("repeated id")
        if texts.count(q["question"].casefold()) > 1: yield bad("repeated question")
        if q["category"] not in CATEGORIES: yield bad("unknown category")
        if q["difficulty"] not in DIFFICULTIES: yield bad("unknown difficulty")
        if q["age"] < 13: yield bad("the audience starts at 13")
        if len(q["answers"]) != 4 or len({a.casefold() for a in q["answers"]}) != 4: yield bad("needs four different answers")
        if not (q["question"].startswith("¿") and q["question"].endswith("?")): yield bad("question marks")
        if not q["source"] or not q["url"].startswith("https://"): yield bad("no source")
        if bool(q["reviewer"]) != bool(q["reviewedOn"]): yield bad("half reviewed")
        for name, text in [("question", q["question"]), ("explanation", q["explanation"])] + [("answer", a) for a in q["answers"]]:
            if not text or text != text.strip(): yield bad(f"empty or badly trimmed {name}")
            if len(text) > LIMITS[name]: yield bad(f"{name} of {len(text)} characters, at most {LIMITS[name]}")


def numbers(words, count):
    if words == ["all"]: return set(range(1, count + 1))
    chosen = set()
    for word in words:
        first, _, last = word.partition("-")
        chosen |= set(range(int(first), int(last or first) + 1))
    if not chosen or min(chosen) < 1 or max(chosen) > count: sys.exit(f"Numbers go from 1 to {count}")
    return chosen


def write_list(questions):
    done = sum(bool(q["reviewer"]) for q in questions)
    lines = [
        "# Preguntas de Trivia", "",
        "Lista creada por `tools/trivia/review.py`: los cambios se hacen en `questions.json`, no aquí.", "",
        f"Revisadas: {done} de {len(questions)}. Las que faltan solo aparecen en versiones de desarrollo.", "",
        "Al revisar, comprueba que la respuesta es correcta, que las otras tres no lo son y que se entiende desde los 13 años.",
    ]
    for category, name in CATEGORIES.items():
        lines += ["", f"## {name}"]
        for number, q in enumerate(questions, 1):
            if q["category"] != category: continue
            state = f"Revisada por {q['reviewer']} el {q['reviewedOn']}" if q["reviewer"] else "Sin revisar"
            lines += [
                "", f"**{number}. {q['question']}**", "",
                f"- Correcta: **{q['answers'][0]}**", f"- Otras: {'; '.join(q['answers'][1:])}",
                f"- Explicación: {q['explanation']}",
                f"- Dificultad {DIFFICULTIES[q['difficulty']]}. Fuente: [{q['source']}]({q['url']}). {state}.",
            ]
    LIST.write_text("\n".join(lines) + "\n", encoding="utf-8")


def main(words):
    bank = json.loads(BANK.read_text(encoding="utf-8"))
    questions = bank["questions"]
    if words:
        if words[0] != "approve" or len(words) < 3: sys.exit(__doc__)
        for number in numbers(words[2:], len(questions)):
            questions[number - 1].update(reviewer=words[1], reviewedOn=datetime.date.today().isoformat())
    found = list(faults(questions))
    if found: sys.exit("\n".join(found))
    if words: BANK.write_text(json.dumps(bank, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    write_list(questions)
    reviewed = [q["difficulty"] for q in questions if q["reviewer"]]
    ready = all(reviewed.count(d) >= n for d, n in NEEDED.items())
    print(f"{len(questions)} questions, {len(reviewed)} reviewed; a release build", "includes Trivia" if ready else "keeps Trivia as planned")


if __name__ == "__main__":
    main(sys.argv[1:])
