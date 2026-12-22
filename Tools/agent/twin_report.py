"""从本批 Unity 日志计算双环街区的入口时间、补给与回合结果。只读，无第三方依赖。"""
from collections import Counter
from pathlib import Path
import argparse
import re
from statistics import median


def read_match(path):
    rows = {}
    finished = False
    for s in path.read_text("utf-8-sig", errors="replace").splitlines():
        if s.startswith("NEON_MATCH_DONE "):
            finished = True
        if not s.startswith(("NEON_TWIN_ROUND ", "NEON_TWIN_TAKE ", "NEON_SLICE_HEAL ", "NEON_ROUNDRESULT ")):
            continue
        fields = dict(re.findall(r"(\w+)=(\S+)", s))
        record = rows.setdefault(int(fields["r"]), {"items": [], "boxes": [], "heals": []})
        if s.startswith("NEON_TWIN_TAKE "):
            record["items"].append((int(fields["team"]), int(fields["point"])))
            if "box" in fields:
                record["tracks_boxes"] = True
            if fields.get("box") == "1":
                record["boxes"].append((fields["team"], fields["slot"], int(fields["point"])))
        elif s.startswith("NEON_SLICE_HEAL "):
            record["heals"].append((fields["team"], fields["slot"], int(fields["box"]),
                                    float(fields["hp"].replace(",", "."))))
        else:
            record.update(fields)
    if not finished or not rows or not all("site" in r and "winner" in r for r in rows.values()):
        raise ValueError(f"{path.name} 没有完整的双环街区日志，请提供本次构建的已结束对局。")
    return list(rows.values())


def describe(inputs):
    rounds = [r for path in inputs for r in read_match(path)]
    def rate(rows):
        ok = sum(r["att"] == r["winner"] for r in rows)
        return f"{ok}/{len(rows)}（{ok/len(rows):.1%}）" if rows else "无样本"
    def timing(seq):
        return f"{len(seq)}/{len(rounds)}，中位差 {median(seq):.2f} 秒" if seq else "未同时到达"
    entries = [float(r["diff"]) for r in rounds if float(r["diff"])>=0]
    yard = [abs(float(r["porch0"])-float(r["porch1"])) for r in rounds if
            min(float(r["porch0"]),float(r["porch1"]))>=0]
    items = Counter(("攻" if int(r["att"])==team else "守", p)
                    for r in rounds for team,p in r["items"])
    outcome = Counter(r["reason"] for r in rounds)
    lines = [f"完整对局 {len(inputs)} 场，共 {len(rounds)} 回合。", "",
             "| 观测指标 | 结果 |","| --- | --- |",
             f"| 攻方胜 | {rate(rounds)} |"]
    for k,label in enumerate(["A 汽水港","B 巧克力工厂"]):
        rows = [r for r in rounds if int(r["site"])==k]
        lines.append(f"| {label} 攻方胜 | {rate(rows)} |")
    lines += [f"| 两组均通过集合区 | {timing(yard)} |",
              f"| 两个任务入口均有到访 | {timing(entries)} |",
              f"| 两入口首次到访相差不超过 3 秒 | {sum(t<=3 for t in entries)}/{len(rounds)} |",
              f"| 双人报告触发增援 | {sum(r.get('pair')=='1' for r in rounds)}/{len(rounds)} |"]
    for flag in ("攻","守"):
        for lbl,idx in [("队柜",(0,1)),("切片",(2,3,4,5)),("珍珠亭",(6,)),("奶盖亭",(7,))]:
            lines.append(f"| {flag}方{lbl}领取量 | {sum(items[flag,i] for i in idx)} |")
    for side,idx in [("西侧",(2,3)),("东侧",(4,5))]:
        n = sum(items[flag,i] for flag in ("攻","守") for i in idx)
        lines.append(f"| {side}切片领取 | {n} |")
        if all(r.get("tracks_boxes") for r in rounds):
            packed = [(r,t,k) for r in rounds for t,k,s in r["boxes"] if s in idx]
            consumed = [hp for r,t,k in packed for tm,slot,box,hp in r["heals"]
                        if box and tm==t and slot==k]
            lines.append(f"| {side}打包后使用 | {len(consumed)}/{len(packed)} 份，共回复 {sum(consumed):.1f} 点 |")
    if all(r.get("tracks_boxes") for r in rounds):
        direct = [hp for r in rounds for _,_,box,hp in r["heals"] if not box]
        lines.append(f"| 直接吃掉 | {len(direct)} 份，共回复 {sum(direct):.1f} 点 |")
    lines.append("| 回合结果 | "+"，".join(f"{reason} {n}" for reason,n in outcome.items())+" |")
    lines += ["", "入口时间只统计两个区域均有人到过的回合，未抵达保留在总回合分母中。"
              "同一队员也可能先后经过两个入口。领取量按实际完成交互的次数统计。"]
    return "\n".join(lines)


if __name__ == "__main__":
    ap = argparse.ArgumentParser(description=__doc__)
    ap.add_argument("logs", nargs="*", type=Path, help="本批次的 batch_bomb 日志")
    ap.add_argument("--last", type=int, default=6, help="不传路径时取最近几份日志")
    a = ap.parse_args()
    paths = a.logs or sorted(Path("Logs/agent").glob("batch_bomb_*.log"),
                             key=lambda p:p.stat().st_mtime)[-a.last:]
    if not paths or (not a.logs and len(paths)<a.last):
        ap.error("日志数量不足，请在运行过完整对局的项目根目录执行。")
    print(describe(paths))
