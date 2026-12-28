#!/usr/bin/env python3
"""Independent static data/reference-model check. Never claims Unity runtime or shader validation."""
import json
import math
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
LAB = ROOT / "UnityImport" / "Assets" / "DotVfxLab"
DATA = json.loads((LAB / "Data" / "LabCatalog.json").read_text(encoding="utf8"))
ROOTS = ("Kim", "Moc", "Thuy", "Hoa", "Tho", "Loi")
STYLES = {
    "Any": {"Body", "BodyHeavy"},
    "Kim": {"SlashRight", "SlashLeft", "SlashHeavy"},
    "Hoa": {"Fire", "FireHeavy"},
    "Loi": {"Lightning", "LightningHeavy"},
}
WARNING_CAP, CORE_CAP = 12288, 24576
DETAIL_CAP = (6144, 16384, 32768)
TOTAL = 0


def check(condition, description):
    global TOTAL
    if not condition:
        raise AssertionError(description)
    TOTAL += 1


def eligible(spell, root, cultivated):
    return spell["requiredRoot"] in ("Any", root) and (
        spell["minRealm"] == "Pham" or cultivated
    )


def sample(mastery, tick, target_x, target_z):
    """Independent integer-tick hit reference, not C# execution."""
    hit, miss, damage = 0, 0, 0
    for beat in mastery["hits"]:
        if tick < beat["impactTick"]:
            break
        x, z = beat["offsetX"], DATA["aimDistance"] + beat["offsetZ"]
        if (target_x - x) ** 2 + (target_z - z) ** 2 <= beat["radius"] ** 2 + 1e-5:
            hit += 1
            damage += beat["damage"]
        else:
            miss += 1
    return max(0, DATA["startingHP"] - damage), hit, miss


def vertex_bound(beat, tick, tier):
    """Conservative primitive counts from source. Actual renderer may skip zero-alpha segments."""
    if tick < beat["warningTick"]:
        return 0, 0, 0
    style = beat["style"]
    if tick < beat["impactTick"]:
        w = 2 * (49 + 41 + 8 * 5)
        c = 0 if style.startswith("Body") else 2 * (27 if style.startswith("Fire") else 21)
        d = 0 if style.startswith("Body") else 4 * (3, 7, 12)[tier]
        return w, c, d
    t = tick - beat["impactTick"]
    heavy = style.endswith("Heavy")
    if style.startswith("Slash"):
        return (0, 2 * (41 + 41 + 37), 4 * (7, 16, 26)[tier]) if t <= (36 if heavy else 26) else (0, 0, 0)
    if style.startswith("Fire"):
        return (0, 2 * (49 + 39) + 3 * 13 * 4, 4 * (10, 22, 40)[tier]) if t <= (56 if heavy else 49) else (0, 0, 0)
    if style.startswith("Lightning"):
        return (0, 9 * 2 * 4 + (2 if heavy else 1) * 2 * 4 + 2 * 49, 2 * 4 * (4, 8, 14)[tier]) if t <= 22 else (0, 0, 0)
    return (0, 2 * (37 + 25), 4 * (6, 12, 20)[tier]) if t <= 23 else (0, 0, 0)


def main():
    check(DATA["version"] == 1 and DATA["tickRate"] == 60, "format")
    check(DATA["startingHP"] > 0 and DATA["startingEnergy"] > 0, "resources")
    ids = set()
    peaks = [0, 0, 0]
    preclip = [0, 0, 0]
    print("STATIC / REFERENCE MODEL (not Unity execution)")
    for spell in DATA["spells"]:
        sid, root = spell["id"], spell["requiredRoot"]
        check(sid and sid not in ids, "unique ID")
        ids.add(sid)
        check(root in STYLES, "root")
        check((root == "Any" and spell["energy"] == "NguyenKhi" and spell["minRealm"] == "Pham")
              or (root != "Any" and spell["energy"] == "LinhLuc" and spell["minRealm"] == "LuyenKhi"),
              "correct energy/cultivation")
        for candidate in ROOTS:
            for cultivated in (False, True):
                expected = root == "Any" or (root == candidate and cultivated)
                check(eligible(spell, candidate, cultivated) == expected, f"{sid} gate")
        check(len(spell["masteries"]) == 3, "mastery count")
        last_cost = -1
        for rank, mastery in enumerate(spell["masteries"], 1):
            hits = mastery["hits"]
            check(len(hits) == rank, f"{sid} mastery beat count")
            check(last_cost < mastery["cost"] <= DATA["startingEnergy"], "cost")
            last_cost = mastery["cost"]
            duration = mastery["durationTicks"]
            check(0 < duration <= 600, "duration")
            prev_end = -1
            for h in hits:
                check(prev_end < h["warningTick"] < h["impactTick"] < h["recoveryTick"] < duration, "ordering")
                prev_end = h["recoveryTick"]
                check(h["style"] in STYLES[root], "recipe matches root")
                check(0.10 <= h["radius"] <= 5 and h["damage"] > 0 and
                      abs(h["offsetX"]) <= 3 and abs(h["offsetZ"]) <= 3, "geometry")
                check(math.hypot(h["offsetX"], h["offsetZ"]) <= h["radius"], "center dummy in every authored beat")
                for dx, dz in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                    bx = h["offsetX"] + dx * h["radius"]
                    bz = DATA["aimDistance"] + h["offsetZ"] + dz * h["radius"]
                    one = {"hits":[h]}
                    check(sample(one, h["impactTick"] - 1, bx, bz)[1] == 0, "no premature hit")
                    check(sample(one, h["impactTick"], bx, bz)[1] == 1, "on boundary at impact")
                    check(sample(one, h["impactTick"], bx + dx * .1, bz + dz * .1)[2] == 1, "outside by 0.1 m")
            hp_expected = DATA["startingHP"] - sum(h["damage"] for h in hits)
            check(sample(mastery, duration, 0, DATA["aimDistance"]) == (hp_expected, rank, 0), "end center HP")
            check(sample(mastery, duration, 5, DATA["aimDistance"]) == (DATA["startingHP"], 0, rank), "end far miss")
            # Independent timeline oracle: each tick must reflect precisely the cumulative active hit set.
            timeline = []
            for tick in range(duration + 1):
                expected = tuple(h for h in hits if h["impactTick"] <= tick)
                result = sample(mastery, tick, 0, DATA["aimDistance"])
                check(result == (max(0, DATA["startingHP"] - sum(h["damage"] for h in expected)), len(expected), 0), "tick oracle")
                timeline.append(result)
                for tier in range(3):
                    totals = [16 * sum(vertex_bound(h, tick, tier)[c] for h in hits) for c in range(3)]
                    check(totals[0] <= WARNING_CAP, "warning conservative vertex bound")
                    check(totals[1] <= CORE_CAP, "core conservative vertex bound")
                    check(totals[2] <= DETAIL_CAP[tier], "details conservative vertex bound")
                    peaks = [max(a, b) for a,b in zip(peaks,totals)]
                    preclip[tier] = max(preclip[tier],totals[2])
            for tick in range(duration, -1, -3):
                check(sample(mastery, tick, 0, DATA["aimDistance"]) == timeline[tick], "reference scrub replay")
            print(f"{sid} mastery {rank}: {rank} hits, end HP {hp_expected}, "
                  f"cost {mastery['cost']}, {duration} ticks, center/far/boundary passed")
    # Asset paths / GUIDs stable across imports.
    metas = list((ROOT / "UnityImport" / "Assets").rglob("*.meta"))
    guids = []
    for meta in metas:
        lines = meta.read_text().splitlines()
        guid = next(x.split(": ",1)[1] for x in lines if x.startswith("guid: "))
        check(len(guid) == 32 and all(c in "0123456789abcdef" for c in guid), f"{meta.name} guid")
        guids.append(guid)
    check(len(guids) == len(set(guids)), "GUID collision")
    for asset in LAB.rglob("*"):
        if asset.suffix in (".cs", ".shader", ".json") or asset.is_dir():
            check(Path(str(asset) + ".meta").is_file(), f"{asset.name} missing meta")
    check(Path(str(LAB) + ".meta").is_file(), "lab folder meta")
    print("Conservative 16-cast peak vertices (warning/core/details)", peaks)
    print("Detail peak Low/Medium/High", preclip)
    print(f"PASS {TOTAL} assertions; {len(metas)} unique asset/folder GUIDs.")
    print("NOT RUN: Unity C# compile, shader import, Play Mode, screenshots, profiler, build.")


if __name__ == "__main__":
    main()
