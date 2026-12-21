"""Ulan Batur, Diyanet 15534. Run from the repository root with Python 3.10+."""
import datetime as dt
import html
import json
import re
import urllib.request
from pathlib import Path
from zoneinfo import ZoneInfo

URL = "https://namazvakitleri.diyanet.gov.tr/tr-TR/15534/ulan-bator-namaz-vakitleri"
MONTHS = "Ocak Şubat Mart Nisan Mayıs Haziran Temmuz Ağustos Eylül Ekim Kasım Aralık".split()
HEAD = ["Miladi Tarih", "Hicri Tarih", "İmsak", "Güneş", "Öğle", "İkindi", "Akşam", "Yatsı"]
FILE = Path("ulan-batur.json")


def validate(rows):
    if not rows:
        raise ValueError("empty calendar")
    start = dt.date.fromisoformat(min(rows))
    for i, key in enumerate(sorted(rows)):
        times = rows[key]
        if key != (start + dt.timedelta(days=i)).isoformat():
            raise ValueError("missing day before " + key)
        if len(times) != 6 or sorted(set(times)) != times or not all(
            re.fullmatch(r"(?:[01][0-9]|2[0-3]):[0-5][0-9]", v) for v in times
        ):
            raise ValueError("invalid times " + key)


def parse(raw):
    page = html.unescape(raw)
    if URL not in page or "<title>Ulan bator Namaz Vakitleri" not in page:
        raise ValueError("wrong location")
    rows = {}
    for section in ["monthly", "yearly"]:
        match = re.search(r'<table\b[^>]*table-caption-' + section + r'[^>]*>(.*?)</table>', page, re.S)
        if not match or re.findall(r'<th\b[^>]*>(.*?)</th>', match[1], re.S) != HEAD:
            raise ValueError("unexpected Diyanet table " + section)
        part = {}
        for tr in re.findall(r'<tr\b[^>]*>(.*?)</tr>', match[1], re.S):
            cells = [c.strip() for c in re.findall(r'<td\b[^>]*>(.*?)</td>', tr, re.S)]
            if not cells:
                continue
            day, month, year, *_ = cells[0].split()
            key = dt.date(int(year), MONTHS.index(month)+1, int(day)).isoformat()
            if key in part or (key in rows and rows[key] != cells[2:]):
                raise ValueError("duplicate or conflicting date " + key)
            part[key] = cells[2:]
        validate(part)
        if section == "yearly":
            year = min(part)[:4]
            if min(part) != year+"-01-01" or max(part) != year+"-12-31":
                raise ValueError("incomplete year")
        elif not 28 <= len(part) <= 32:
            raise ValueError("incomplete monthly calendar")
        rows.update(part)
    return rows


def update(raw, today):
    current = json.loads(FILE.read_text(encoding="utf-8"))
    if current["id"] != "15534":
        raise ValueError("wrong calendar")
    fresh = parse(raw)
    if today not in fresh:
        raise ValueError("outdated response")
    rows = {**current["days"], **fresh}
    validate(rows)
    changed = sum(current["days"].get(k) != v for k, v in fresh.items())
    print(f"{len(fresh)} checked, {changed} updated, valid through {max(rows)}")
    # Monthly health marker is also visible on the site if the job stops running.
    current.update(days=rows, checkedMonth=today[:7])
    FILE.write_text(json.dumps(current, sort_keys=True, separators=(",", ":")) + "\n", encoding="utf-8")


if __name__ == "__main__":
    with urllib.request.urlopen(URL, timeout=35) as response:
        raw = response.read().decode("utf-8")
    update(raw, dt.datetime.now(ZoneInfo("Asia/Ulaanbaatar")).date().isoformat())
