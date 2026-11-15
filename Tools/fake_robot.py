import sys
from ref_interp import run
a = sys.argv[1:]; a = a[1:] if a[0] == "-q" else a
L = open(a[0]).read().split("\n")
h, w = map(int, L[0].split())
prog = L[1+h:]
while prog and not prog[-1].strip(): prog.pop()
open(a[1], "w").write("\n".join(run(L[1:1+h], prog)) + "\n")
