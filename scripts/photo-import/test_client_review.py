import client_review as cr


def comp(cid, nombre, apellido, pais, club="", code="", nacimiento="2000-05-01T00:00:00+00:00"):
    return {"id": cid, "nombre": nombre, "apellido": apellido, "pais": pais, "club": club,
            "surfScoresCode": code, "fechaNacimiento": nacimiento}


def row(folder, cid="", status="ambiguous"):
    return {"folder": folder, "competitor_id": cid, "competitor_name": "", "country": "",
            "status": status, "chosen_file": "photos/x.webp"}


def test_candidates_keeps_proposed_competitor_first():
    people = [comp("a", "Clara Paola", "Faivre Gonzalez", "Chile"), comp("b", "Clara", "Faivre", "Francia")]
    result = cr.candidates(row("Clara Faivre (CHI)", cid="a"), people)
    assert [c["id"] for c in result][0] == "a"


def test_candidates_lists_all_homonyms():
    people = [comp("a", "Alex", "Suarez", "Ecuador"), comp("b", "Alex", "Suárez", "Perú"),
              comp("c", "Ana", "Pérez", "Perú")]
    result = cr.candidates(row("Alex Suarez"), people)
    assert sorted(c["id"] for c in result) == ["a", "b"]


def test_candidates_finds_typos_for_unmatched():
    people = [comp("a", "Anthony", "Fillingim", "Costa Rica"), comp("b", "Ana", "Pérez", "Perú")]
    result = cr.candidates(row("Anthony Fllingim (CRC)", status="unmatched"), people)
    assert [c["id"] for c in result] == ["a"]


def test_candidates_prefers_same_country_and_caps_at_three():
    people = [comp(str(i), "Juan", f"Perez{i}", "Chile") for i in range(5)] + [comp("pe", "Juan", "Perez", "Perú")]
    result = cr.candidates(row("Juan Peres (PER)", status="unmatched"), people)
    assert len(result) == 3
    assert result[0]["id"] == "pe"


def test_describe_shows_only_identifying_fields():
    text = cr.describe(comp("a", "Alex", "Suárez", "Ecuador", club="Montañita", code="123"))
    assert text == "Alex Suárez · Ecuador · Montañita · nac. 2000 · SurfScores 123"
    assert "@" not in text


def test_apply_answers_sets_choice_and_none():
    rows = [row("Alex Suarez"), row("Kai Lenny", status="unmatched"), row("Sin respuesta")]
    people = {"b": comp("b", "Alex", "Suárez", "Perú")}
    answers = {"Alex Suarez": ("2", ["a", "b"]), "Kai Lenny": ("Ninguno", ["x"]), "Sin respuesta": ("", ["y"])}
    updated = cr.apply_answers(rows, answers, people)
    assert updated[0]["status"] == "matched"
    assert updated[0]["competitor_id"] == "b"
    assert updated[0]["competitor_name"] == "Alex Suárez"
    assert updated[0]["country"] == "Perú"
    assert updated[1]["status"] == "unmatched"
    assert updated[1]["competitor_id"] == ""
    assert updated[2]["status"] == "ambiguous"


def test_apply_answers_ignores_choice_without_candidate():
    rows = [row("Alex Suarez")]
    updated = cr.apply_answers(rows, {"Alex Suarez": ("3", ["a"])}, {})
    assert updated[0]["status"] == "ambiguous"
