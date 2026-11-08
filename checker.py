#!/usr/bin/env python3
"""Run your MineScript IDE in -q mode on every tests/input_NNN.txt and diff
the produced log against tests/expected_NNN.txt.

usage:  python checker.py "path/to/robot.exe"            (all tests)
        python checker.py robot.exe -t 12 -t 53          (only some)
        python checker.py robot.exe --strict-eol         (also compare \\r\\n vs \\n)
        python checker.py "dotnet run --project Minescript --" ...   (command with spaces is fine)
"""
import argparse, os, re, shlex, subprocess, sys, tempfile

HERE = os.path.dirname(os.path.abspath(__file__))

def norm(text, strict):
    if not strict:
        text = text.replace("\r\n", "\n")
    return text.rstrip("\n") if not strict else text

def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("exe", help="command that starts your app (quote it if it has spaces)")
    ap.add_argument("--tests", default=os.path.join(HERE, "tests"))
    ap.add_argument("-t", "--only", type=int, action="append", help="test number (repeatable)")
    ap.add_argument("--strict-eol", action="store_true")
    ap.add_argument("--timeout", type=float, default=10)
    ap.add_argument("--keep", help="directory to keep your produced outputs in")
    a = ap.parse_args()

    names = {}
    np = os.path.join(a.tests, "names.txt")
    if os.path.exists(np):
        for l in open(np, encoding="utf8"):
            k, _, v = l.rstrip("\n").partition(" "); names[k] = v

    nums = sorted(int(m.group(1)) for f in os.listdir(a.tests)
                  if (m := re.fullmatch(r"input_(\d+)\.txt", f)))
    if a.only: nums = [n for n in nums if n in a.only]
    out_dir = a.keep or tempfile.mkdtemp(prefix="ms_out_")
    os.makedirs(out_dir, exist_ok=True)
    cmd = shlex.split(a.exe, posix=(os.name != "nt"))

    failed = []
    for n in nums:
        inp = os.path.join(a.tests, f"input_{n:03d}.txt")
        exp = os.path.join(a.tests, f"expected_{n:03d}.txt")
        out = os.path.join(out_dir, f"output_{n:03d}.txt")
        if os.path.exists(out): os.remove(out)
        reason = None
        try:
            p = subprocess.run(cmd + ["-q", inp, out], capture_output=True,
                               text=True, timeout=a.timeout)
            if p.returncode != 0:
                reason = f"exit code {p.returncode}\n" + (p.stderr or p.stdout)[-600:]
        except subprocess.TimeoutExpired:
            reason = "timeout (hang? infinite loop in your code?)"
        if reason is None:
            if not os.path.exists(out):
                reason = "no output file was created"
            else:
                got = norm(open(out, encoding="utf8", newline="").read(), a.strict_eol).split("\n")
                want = norm(open(exp, encoding="utf8", newline="").read(), a.strict_eol).split("\n")
                if got != want:
                    for i in range(max(len(got), len(want))):
                        g = got[i] if i < len(got) else "<missing>"
                        w = want[i] if i < len(want) else "<missing>"
                        if g != w:
                            reason = (f"first difference at log line {i+1}:\n"
                                      f"    expected: {w!r}\n    got:      {g!r}")
                            break
        if reason:
            failed.append(n)
            print(f"FAIL #{n:03d} {names.get(f'{n:03d}', '')}\n  {reason}\n  input: {inp}")
    print(f"\n{len(nums) - len(failed)}/{len(nums)} passed. Your outputs are in {out_dir}")
    if failed: print("failed:", ", ".join(f"{n:03d}" for n in failed))
    sys.exit(1 if failed else 0)

if __name__ == "__main__":
    main()
