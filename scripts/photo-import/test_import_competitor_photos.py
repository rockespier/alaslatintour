import import_competitor_photos as icp


def comp(cid, nombre, apellido, pais):
    return {"id": cid, "nombre": nombre, "apellido": apellido, "pais": pais}


def test_parse_folder_name_with_ioc():
    assert icp.parse_folder_name("Alex Suárez (ECU)") == ("Alex Suárez", "ECU")


def test_parse_folder_name_tolerates_trailing_spaces():
    assert icp.parse_folder_name("  Ana Pérez (PER)  ") == ("Ana Pérez", "PER")


def test_parse_folder_name_without_country():
    assert icp.parse_folder_name("Kai Lenny") == ("Kai Lenny", None)


def test_parse_folder_name_ignores_colors_folder():
    assert icp.parse_folder_name("00 - colores ") is None
    assert icp.parse_folder_name("") is None


def test_normalize():
    assert icp.normalize("  Adrián  de Osma ") == "adrian de osma"


def test_match_exact():
    competitors = [comp("1", "Alex", "Suárez", "Ecuador"), comp("2", "Ana", "Pérez", "Perú")]
    status, found = icp.match("alex suarez", "ECU", competitors)
    assert status == "matched"
    assert found["id"] == "1"


def test_match_homonym_resolved_by_country():
    competitors = [comp("1", "Juan", "Torres", "Chile"), comp("2", "Juan", "Torres", "Perú")]
    status, found = icp.match("Juan Torres", "PER", competitors)
    assert status == "matched"
    assert found["id"] == "2"


def test_match_homonym_without_country_is_ambiguous():
    competitors = [comp("1", "Juan", "Torres", "Chile"), comp("2", "Juan", "Torres", "Perú")]
    status, found = icp.match("Juan Torres", None, competitors)
    assert status == "ambiguous"
    assert found is None


def test_match_partial_tokens_single_candidate_is_ambiguous():
    competitors = [comp("1", "Alex", "Suárez Mora", "Ecuador"), comp("2", "Ana", "Pérez", "Perú")]
    status, found = icp.match("Alex Suarez", "ECU", competitors)
    assert status == "ambiguous"
    assert found["id"] == "1"


def test_match_unmatched():
    competitors = [comp("1", "Alex", "Suárez", "Ecuador")]
    assert icp.match("Nadie Conocido", "BRA", competitors) == ("unmatched", None)


def test_square_crop_box_contains_face_and_stays_inside():
    face = (1800, 900, 400, 400)
    left, top, right, bottom = icp.square_crop_box(4000, 3000, face)
    assert right - left == bottom - top
    assert 0 <= left and 0 <= top and right <= 4000 and bottom <= 3000
    fx, fy, fw, fh = face
    assert left <= fx and top <= fy and fx + fw <= right and fy + fh <= bottom
    assert right - left == round(2.6 * 400)


def test_square_crop_box_near_edge_is_clamped():
    left, top, right, bottom = icp.square_crop_box(1000, 800, (900, 10, 90, 90))
    assert right <= 1000 and top >= 0
    assert right - left == bottom - top


def test_square_crop_box_without_face_is_centered():
    assert icp.square_crop_box(4000, 3000, None) == (500, 0, 3500, 3000)
