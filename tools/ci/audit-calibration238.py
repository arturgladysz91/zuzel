"""Inventory calibration failures without changing test expectations or receipts."""
import argparse
from collections import Counter
import hashlib
import json
from pathlib import Path
import re
import subprocess
import sys
import shutil
from uuid import uuid4
from zipfile import ZipFile


PARENT = "2221129c5c4443ede87c518686aca5fbee37066c"
HEADER = re.compile(r"^(FAIL|ERROR): ([\w.]+) \(([\w.]+)\)(?: (\(autocrlf='(?:true|false)'\)))?", re.M)
SOURCES = (
    ("state-feasible-throttle", "base173", "tools/shared-world-speedway/RearWheelDynamics.cs"),
    ("track-grip-root-cause", "base", "tools/shared-world-speedway/CurveBoundaryAudit.cs"),
    ("dynamic-axle-load", "base", "tools/shared-world-speedway/RearWheelDynamics.cs"),
    ("throttle-decision-audit", "base", "tools/shared-world-speedway/RearWheelDynamics.cs"),
)


def issues(path):
    raw = path.read_text(encoding="utf-8-sig", errors="replace")
    hits = list(HEADER.finditer(raw))
    rows = []
    for i, match in enumerate(hits):
        block = raw[match.end():hits[i + 1].start() if i + 1 < len(hits) else len(raw)]
        outcome, method, case, parameter = match.groups()
        if re.search(r"FileNotFoundError:|KeyError:.*(?:archive|zip)", block):
            category = "missing-path-or-archive-member"
        elif "could not fetch" in block or "proxy" in block or "PermissionError:" in block:
            category = "checkout-or-runner-infrastructure"
        elif "CalledProcessError:" in block:
            category = "child-verifier-error"
        elif re.search(r"digest|Frozen|hashlib|rev-parse|hexdigest|frozen|evidence", block, re.I):
            category = "frozen-source-or-evidence-comparison"
        else:
            category = "inspect-test-assertion"
        rows.append(dict(Outcome=outcome, Method=method, Case=case, Parameter=parameter, Category=category))
    total = int(re.search(r"Ran (\d+) tests?", raw).group(1))
    return rows, total


def identity(row):
    return row["Outcome"], row["Case"], row["Method"], (row.get("Parameter") or "").strip("()")


def source_comparisons(root):
    for study, key, path in SOURCES:
        manifest = json.loads((root / "docs/experiments" / study / "INPUTS.json").read_bytes())
        files = manifest["files"]
        entry = files[path] if isinstance(files, dict) else next(row for row in files if row["path"] == path)
        expected = entry if isinstance(entry, str) else entry["sha256"]
        normalize = False if isinstance(entry, str) else entry.get("text_lf", entry.get("normalize_crlf", False))
        measured = []
        windows_checkout = []
        for rev in (manifest[key], PARENT):
            blob = subprocess.check_output(["git", "show", f"{rev}:{path}"], cwd=root)
            if normalize:
                blob = blob.replace(b"\r\n", b"\n")
            measured.append(hashlib.sha256(blob).hexdigest())
            crlf = blob.replace(b"\r\n", b"\n").replace(b"\n", b"\r\n")
            windows_checkout.append(hashlib.sha256(crlf).hexdigest())
        yield dict(Study=study, Path=path, FrozenRevision=manifest[key], CompareTo=PARENT, Expected=expected,
                   DigestAtFrozen=measured[0], DigestAtParent=measured[1], FrozenMatches=expected == measured[0],
                   ParentMatches=expected == measured[1], FrozenWindowsCheckoutMatches=expected == windows_checkout[0],
                   ParentWindowsCheckoutMatches=expected == windows_checkout[1])


def child_probes(root, scratch):
    docs = root / "docs/experiments"
    work = scratch / f"calibration238-{uuid4().hex}"
    work.mkdir()
    temporary = str(work)
    try:
        commands = [
            ("dynamic-axle-load", ["tools/dynamic-axle-load/verify176.py"], []),
            ("state-feasible-throttle", ["tools/state-feasible-throttle/verify174.py"], []),
            ("three-lap-global-planning", ["tools/three-lap-global-planning/analyze172.py", temporary, temporary, "--audit-only"],
             ["172-development.zip", "172-validation-K4.zip", "172-validation-C0.zip", "172-protocol.zip"]),
            ("throttle-decision-audit", ["tools/throttle-decision-audit/verify173.py", temporary],
             ["173-diagnostics.zip", "173-native.zip"]),
            ("track-grip-root-cause", ["tools/track-grip-root-cause/verify175.py"], []),
        ]
        for study, args, archives in commands:
            absent = [name for name in archives if not (docs / study / name).is_file()]
            if absent:
                yield dict(Study=study, MissingArchives=absent)
                continue
            for name in archives:
                with ZipFile(docs / study / name) as archive:
                    archive.extractall(temporary)
            subprocess_result = subprocess.run([sys.executable, *args], cwd=root, text=True, capture_output=True, timeout=160)
            message = subprocess_result.stderr.strip().splitlines()[-1:] or subprocess_result.stdout.strip().splitlines()[-1:]
            yield dict(Study=study, Exit=subprocess_result.returncode, ArchivesPresent=archives,
                       LastLine=[line.replace(str(root), "<repository>").replace(temporary, "<temporary>") for line in message])

    finally:
        if work.resolve().parent == scratch:
            shutil.rmtree(work)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("root", type=Path)
    parser.add_argument("parent_log", type=Path)
    parser.add_argument("study_log", type=Path)
    parser.add_argument("hosted_parent", type=Path)
    parser.add_argument("output", type=Path)
    args = parser.parse_args()
    root = args.root.resolve()
    parent, p_total = issues(args.parent_log)
    study, total = issues(args.study_log)
    hosted = json.loads(args.hosted_parent.read_bytes())
    parents = Counter(map(identity, parent))
    current = Counter(map(identity, study))
    assert hosted["Revision"] == PARENT
    result = dict(Parent=PARENT, LocalParentCount=p_total, LocalStudyCount=total,
                  LocalParentIssues=parent, LocalStudyIssues=study,
                  StudyOnly=list((current - parents).elements()), ParentOnly=list((parents - current).elements()),
                  HostedParentIdentitiesNotReproducedLocally=sorted(set(map(identity, hosted["Cases"])) - parents.keys()),
                  HistoricalBlobChecks=list(source_comparisons(root)), ChildVerifiers=list(child_probes(root, args.output.resolve().parent)))
    args.output.write_bytes((json.dumps(result, indent=2) + "\n").encode())


if __name__ == "__main__":
    main()
