import argparse
import collections
import gzip
import hashlib
import json
import re
import shutil
from pathlib import Path
from time import perf_counter

parser = argparse.ArgumentParser(description="Review verified early high-speed preparation examples.")
parser.add_argument("training", type=Path)
root = parser.parse_args().training
data = root / "library.json.gz"
original = root / "library-original.json.gz"
if not original.exists():
    shutil.copyfile(data, original)
prior = original.read_bytes()
raw = gzip.decompress(prior)
watch = perf_counter()
library = json.loads(raw)
# This is the archived Motoarena half-lap axis used by the training samples.
half = 159.38937497138977
categories = ["StraightAcceleration", "OutwardAlignment", "Countersteering", "HighSpeedPreparation",
              "SlideInitiation", "PoweredSlide", "RollRecovery", "ExitAcceleration", "EmergencyRecovery"]
rows = []
for exemplar in library["Examples"]:
    remaining = half - (exemplar["Station"] % half)
    speed = exemplar["Input"][0] * 3.6
    action = exemplar["Action"]
    if (exemplar["Technique"] != 8 and 17 < remaining <= 48 and speed >= 94
            and (action["Bike"]["Drive"] <= .25 or action["Target"]["X"] >= .03)):
        rows.append({"Source": exemplar["Source"], "Station": exemplar["Station"], "MetersToEntry": remaining,
                     "Kph": speed, "PriorTag": exemplar["Technique"], "Drive": action["Bike"]["Drive"],
                     "ForeTarget": action["Target"]["X"]})
        exemplar["Technique"] = 3

label = rb'("Technique":\s*)([0-8])'
assert len(re.findall(label, raw)) == len(library["Examples"])
tags = iter(str(item["Technique"]).encode() for item in library["Examples"])
updated_payload = re.sub(label, lambda match: match[1] + next(tags), raw)
assert re.sub(label, rb"\1?", raw) == re.sub(label, rb"\1?", updated_payload)
updated = gzip.compress(updated_payload, compresslevel=5, mtime=0)
temp = data.with_suffix(".tmp")
temp.write_bytes(updated)
temp.replace(data)

summary = root / "library-summary.json"
receipt = json.loads(summary.read_bytes())
counts = collections.Counter(item["Technique"] for item in library["Examples"])
receipt["Coverage"] = [{"Technique": name, "Count": counts[k]} for k, name in enumerate(categories)]
receipt["LabelReview"] = {"Rows": len(rows), "Seconds": perf_counter() - watch,
                          "OriginalSHA256": hashlib.sha256(prior).hexdigest(),
                          "ReviewedSHA256": hashlib.sha256(updated).hexdigest(),
                          "Changed": "Only role labels. Numeric JSON and verified controls preserved byte for byte."}
summary.write_text(json.dumps(receipt, indent=2) + "\n", encoding="utf-8", newline="\n")
(root / "early-preparation.json").write_text(json.dumps({"Examples": rows, **receipt["LabelReview"]}, indent=2) + "\n",
                                              encoding="utf-8", newline="\n")
