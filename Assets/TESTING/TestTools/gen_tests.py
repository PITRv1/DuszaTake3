import os, random, sys
from ref_interp import run

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "tests")
os.makedirs(OUT, exist_ok=True)

A = ["1 5", ">.@#."]
B = ["1 3", "..>"]
C = ["1 3", ".>@"]
D = ["3 3", ".#.", ".>@", "..."]
E = ["5 10", ".#..@..#.@", ".#.##.##..", ">.@.@@.@.#", "##.#..#.#.", ".@..#..@.."]  # video map
F = ["1 1", ">"]
G = ["4 4", "v..@", ".##.", "@..#", "#.<."]

COUNT = """set count to 0
set fal to isThere 1
set megy to not fal
while megy
  set arany to isThere 2
  if arany
    step forward 1
    mine here
    set count to count + 1
  else
    step forward 1
  set fal to isThere 1
  set megy to not fal
print count""".split("\n")

# (name, map, program, hand_expected or None). hand_expected = verified by hand from the PDF.
H_ = []
def h(name, m, prog, exp=None):
    H_.append((name, m, prog.strip("\n").split("\n") if prog.strip() else [],
               exp.strip("\n").split("\n") if exp else None))

h("empty program", A, "", "EOR")
h("pdf example", A, """
set arany to isThere 2
set count to 0
turn by 0
print arany
if false
  print 1
else
  set x to isThere 3
  print 9""", """
1 isThere 2 false
2
3 turn by 0
4 print false
5
7
8 isThere 3 E_BAD_ARG
EOR""")
h("walk into wall", A, "step forward 2\nmine here\nstep forward 1",
  "1 step forward 2\n2 mine here\n3 step forward 1 E_BEDROCK_HIT\nEOR")
h("map edge is wall", B, "set a to isThere 0\nset b to isThere 1\nset c to isThere 2\nstep forward 1",
  "1 isThere 0 false\n2 isThere 1 true\n3 isThere 2 false\n4 step forward 1 E_BEDROCK_HIT\nEOR")
h("turning", D, "turn by 1\nset w to isThere 1\nturn by 3\nset g to isThere 2",
  "1 turn by 1\n2 isThere 1 true\n3 turn by 3\n4 isThere 2 true\nEOR")
h("mined gold disappears", C, """
set a to isThere 2
step forward 1
mine here
turn by 2
step forward 1
turn by 2
set b to isThere 2
set c to isThere 0""", """
1 isThere 2 true
2 step forward 1
3 mine here
4 turn by 2
5 step forward 1
6 turn by 2
7 isThere 2 false
8 isThere 0 true
EOR""")
h("arith and compare", A, """
set a to 3 * 4
set b to a - 20
print b
set c to a >= 12
print c
set d to c = true
print d""", "1\n2\n3 print -8\n4\n5 print true\n6\n7 print true\nEOR")
h("if branch taken, else not logged", A, "set a to true\nif a\n  print 1\nelse\n  print 2\nprint 3",
  "1\n2\n3 print 1\n6 print 3\nEOR")
h("while false", A, "set a to false\nwhile a\n  print 1\nprint 2", "1\n2\n4 print 2\nEOR")
h("else binds to inner if", A, """
set a to true
set b to false
if a
  if b
    print 1
  else
    print 2
else
  print 3""", "1\n2\n3\n4\n6\n7 print 2\nEOR")
h("3 levels, odd indents", A, """
set go to true
while go
   if go
        if go
             print 1
             set go to false
print 2""", "1\n2\n3\n4\n5 print 1\n6\n2\n7 print 2\nEOR")
h("nested if/else after inner block", A, """
set a to false
if a
  print 1
else
  print 2
  if true
    print 3
print 4""", "1\n2\n4\n5 print 2\n6\n7 print 3\n8 print 4\nEOR")

errs = [
 ("print y", "1 print E_UNINITIALIZED"),
 ("set a to isThere w", "1 isThere E_UNINITIALIZED"),
 ("turn by x", "1 turn by E_UNINITIALIZED"),
 ("step forward x", "1 step forward E_UNINITIALIZED"),
 ("turn by true", "1 turn by true E_BAD_ARG"),
 ("step forward true", "1 step forward true E_BAD_ARG"),
 ("set a to isThere true", "1 isThere true E_BAD_ARG"),
 ("set a to isThere 3", "1 isThere 3 E_BAD_ARG"),
 ("step forward 0", "1 step forward 0"),
 ("turn by 4", "1 turn by 4"),
 ("mine here", "1 mine here E_NO_GOLD"),
 ("set a to true + y", "1 E_BAD_OPERAND"),
 ("set a to y + 1", "1 E_UNINITIALIZED"),
 ("set a to 1 + y", "1 E_UNINITIALIZED"),
 ("set a to true or d", "1 E_UNINITIALIZED"),
 ("set a to false and d", "1 E_UNINITIALIZED"),
 ("set a to 1 = true", "1 E_BAD_OPERAND"),
 ("set a to true <> 1", "1 E_BAD_OPERAND"),
 ("set a to y = 1", "1 E_UNINITIALIZED"),
 ("set a to 1 and 2", "1 E_BAD_OPERAND"),
 ("set a to true < false", "1 E_BAD_OPERAND"),
 ("set a to not 5", "1 E_BAD_OPERAND"),
 ("set a to not y", "1 E_UNINITIALIZED"),
 ("while x", "1 E_UNINITIALIZED"),
 ("if 5\n  print 1", "1 E_NON_BOOL_CONDITION"),
 ("set x to 1\nset x to true", "1\n2 E_TYPE_MISMATCH"),
 ("set x to true\nset x to 1 + 1", "1\n2 E_TYPE_MISMATCH"),
 ("set x to 1\nset y to true\nset x to y", "1\n2\n3 E_TYPE_MISMATCH"),
 ("set x to 1\nif x\n  print 1", "1\n2 E_NON_BOOL_CONDITION"),
 ("set n to 0 - 1\nstep forward n", "1\n2 step forward -1 E_BAD_ARG"),
 ("set n to 0 - 1\nturn by n", "1\n2 turn by -1 E_BAD_ARG"),
 ("set n to 0 - 1\nset a to isThere n", "1\n2 isThere -1 E_BAD_ARG"),
 ("set a to isThere 1\nprint a", "1 isThere 1 false\n2 print false"),
 ("set a to 7\nset b to a\nprint b", "1\n2\n3 print 7"),
 ("set a to 100 * 100\nprint a", "1\n2 print 10000"),
 ("set a to 2 <> 3\nset b to true <> false\nprint b", "1\n2\n3 print true"),
 ("set a to 5\nset b to 5\nset c to a <= b\nset d to a < b\nprint c\nprint d",
  "1\n2\n3\n4\n5 print true\n6 print false"),
]
for i, (p, exp) in enumerate(errs):
    full = exp + "\nEOR" if not exp.endswith("EOR") else exp
    # programs whose last log line has no error/EOR yet: append EOR
    h(f"err/{i}: {p.splitlines()[0]}", A, p, full)

# mine on map where robot stands on nothing; multi-line error positions
h("error inside nested loop", A, "set i to true\nwhile i\n  if i\n    mine here\n", None)
h("print bool/int mix", A, "print true\nprint 0\nprint false", "1 print true\n2 print 0\n3 print false\nEOR")
h("single cell map", F, "set a to isThere 1\nstep forward 1", "1 isThere 1 true\n2 step forward 1 E_BEDROCK_HIT\nEOR")

# limit tests (generated, not hand-expected except structure)
h("limit: infinite while", A, "while true\n  print 1", None)
h("limit: 1000 prints", A, "\n".join(["print 1"] * 1000), None)
h("limit: 1001 prints", A, "\n".join(["print 1"] * 1001), None)
h("limit: 999 prints", A, "\n".join(["print 1"] * 999), None)
# the PDF 'count' program on several maps (gold in path, wall, edge)
for m in (A, B, C, E, G, ["1 6", ">@@@@@"], ["2 6", ">.@.@.", "......"], ["1 4", ">..@"]):
    h("count program", m, "\n".join(COUNT), None)
h("video program on video map", E, """
set count to 0
set megy to true
while megy
  set arany to isThere 2
  if arany
    step forward 1
    mine here
    set count to count + 1
  else
    step forward 1
  set fal to isThere 1
  set megy to not fal
print count""", None)
h("explore all directions", G, """
set n to 0
while n < 4
  set a to isThere 0
  set w to isThere 1
  set g to isThere 2
  turn by 1
  set n to n + 1""", None)

# ---------- random programs ----------
def rand_map(rng):
    h_, w_ = rng.randint(1, 6), rng.randint(1, 8)
    cells = [[rng.choices(".#@", [6, 2, 2])[0] for _ in range(w_)] for _ in range(h_)]
    r, c = rng.randrange(h_), rng.randrange(w_)
    cells[r][c] = rng.choice("><^v")
    return [f"{h_} {w_}"] + ["".join(x) for x in cells]

IV = ["a", "b", "n", "i"]; BV = ["f", "g", "c"]
def rand_prog(rng):
    lines = []
    emit = lambda ind, s: lines.append(" " * ind + s)
    def iv(): return rng.choice(IV)
    def bv(): return rng.choice(BV)
    def num(): return str(rng.choice([0, 1, 1, 2, 3, 5, 10, 100]))
    def ioperand(): return iv() if rng.random() < .6 else num()
    def boperand(): return bv() if rng.random() < .7 else rng.choice(["true", "false"])
    def maybe_break(s):
        if rng.random() < 0.05:
            tk = s.split(" ")
            j = rng.randrange(len(tk)); tk[j] = rng.choice(IV + BV + ["true", "7", "zz"])
            return " ".join(tk)
        return s
    def iexpr():
        k = rng.random()
        if k < .3: return ioperand()
        return f"{ioperand()} {rng.choice(['+','-','*'])} {ioperand()}"
    def bexpr():
        k = rng.random()
        if k < .15: return boperand()
        if k < .25: return f"not {boperand()}"
        if k < .45: return f"isThere {rng.choice([0,0,1,1,2,2,2,3])}"
        if k < .65: return f"{ioperand()} {rng.choice(['<','<=','>','>=','=','<>'])} {ioperand()}"
        if k < .8: return f"{boperand()} {rng.choice(['and','or','=','<>'])} {boperand()}"
        return boperand()
    def cond(): return bv() if rng.random() < .85 else rng.choice(["true", "false", iv()])
    def simple(ind):
        k = rng.random()
        if k < .22: emit(ind, maybe_break(f"set {iv()} to {iexpr()}"))
        elif k < .42: emit(ind, maybe_break(f"set {bv()} to {bexpr()}"))
        elif k < .52: emit(ind, f"print {rng.choice(IV + BV)}")
        elif k < .70: emit(ind, f"step forward {rng.choice(['0','1','1','1','2',iv()])}")
        elif k < .85: emit(ind, f"turn by {rng.choice(['0','1','1','2','3',iv()])}")
        else: emit(ind, "mine here")
    def stmt(ind, depth):
        r = rng.random()
        if depth < 3 and r < .22:
            kind = rng.choice(["if", "ifelse", "while"])
            emit(ind, ("while " if kind == "while" else "if ") + cond())
            blk(ind + rng.randint(1, 4), depth + 1, rng.randint(1, 3))
            if kind == "ifelse":
                emit(ind, "else"); blk(ind + rng.randint(1, 4), depth + 1, rng.randint(1, 3))
        else: simple(ind)
    def blk(ind, depth, n):
        for _ in range(n): stmt(ind, depth)
    if rng.random() < .93:
        for v in rng.sample(IV, rng.randint(3, 4)): emit(0, f"set {v} to {num()}")
        for v in rng.sample(BV, rng.randint(2, 3)): emit(0, f"set {v} to {rng.choice(['true','false'])}")
    blk(0, 0, rng.randint(3, 14))
    return lines

rng = random.Random(20261107)
cases = [(n, m, p, e) for n, m, p, e in H_]
for _ in range(160):
    cases.append(("random", rand_map(rng), rand_prog(rng), None))

# ---------- write + self-check ----------
bad = 0
for idx, (name, m, prog, exp) in enumerate(cases, 1):
    got = run(m[1:], prog)
    if exp is not None and got != exp:
        bad += 1
        print(f"HAND-EXPECTED MISMATCH in #{idx} ({name}):\n  expected {exp}\n  got      {got}")
    with open(f"{OUT}/input_{idx:03d}.txt", "w", newline="\n") as f:
        f.write("\n".join(m + prog) + "\n")
    with open(f"{OUT}/expected_{idx:03d}.txt", "w", newline="\n") as f:
        f.write("\n".join(got) + "\n")
    with open(f"{OUT}/names.txt", "a" if idx > 1 else "w") as f:
        f.write(f"{idx:03d} {name}\n")
print(len(cases), "tests written;", bad, "hand-expected mismatches")
