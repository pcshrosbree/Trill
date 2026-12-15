#!/usr/bin/env python3
"""Print the newest listed stable version of Microsoft.CodeAnalysis.CSharp on nuget.org.

Reads the package's registration index, which marks each version as listed or not, and chooses the newest by comparing
version numbers, not by position in the list. Unlisted versions are skipped, so the newest listed stable version is
chosen. Only major.minor.patch versions count, the form the workflow accepts. Exits non-zero if nuget.org cannot be
read or no version qualifies.

Usage: newest_stable_roslyn.py [--index FILE]   (FILE: a saved registration index, for testing without the network)
"""
import gzip
import json
import re
import sys
import urllib.request

INDEX_URL = "https://api.nuget.org/v3/registration5-gz-semver2/microsoft.codeanalysis.csharp/index.json"
# ASCII digits and a whole-string match, exactly what the workflow's bash guard accepts.
STABLE = re.compile(r"([0-9]+)\.([0-9]+)\.([0-9]+)")


def fetch(url):
    request = urllib.request.Request(url, headers={"User-Agent": "trill-ci", "Accept-Encoding": "gzip"})
    with urllib.request.urlopen(request, timeout=60) as response:
        data = response.read()
    if data[:2] == b"\x1f\x8b":
        data = gzip.decompress(data)
    return json.loads(data)


def listed_stable_versions(index, load_page):
    for page in index["items"]:
        leaves = page.get("items")
        if leaves is None:
            leaves = load_page(page["@id"])["items"]
        for leaf in leaves:
            entry = leaf["catalogEntry"]
            version = entry["version"].split("+", 1)[0]
            if entry.get("listed", True) and STABLE.fullmatch(version):
                yield version


def newest(versions):
    def key(version):
        return tuple(int(part) for part in STABLE.fullmatch(version).groups())
    return max(versions, key=key)


def main(argv):
    if len(argv) == 3 and argv[1] == "--index":
        with open(argv[2], encoding="utf-8") as f:
            index = json.load(f)
        load_page = lambda url: sys.exit(f"page {url} not inlined in the test index")
    else:
        index = fetch(INDEX_URL)
        load_page = fetch
    versions = list(listed_stable_versions(index, load_page))
    if not versions:
        sys.exit("no listed stable version found")
    print(newest(versions))


if __name__ == "__main__":
    main(sys.argv)
