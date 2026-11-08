"""Reference MineScript interpreter, written from the DUSZA 2026/27 spec.
run(map_lines, prog_lines) -> list of log lines (without trailing newline)."""

KEYWORDS = {"and","by","else","false","forward","here","if","isThere","mine",
            "not","or","print","set","step","to","true","turn","while"}
DIRS = {'>': (0, 1), '^': (-1, 0), '<': (0, -1), 'v': (1, 0)}
LEFT = {'>': '^', '^': '<', '<': 'v', 'v': '>'}
LIMIT = 1000

class Err(Exception):
    def __init__(self, code): self.code = code
class Limit(Exception): pass

def fmt(v): return ("true" if v else "false") if type(v) is bool else str(v)
def isint(v): return type(v) is int
def isbool(v): return type(v) is bool

def run(map_lines, prog_lines):
    grid = [list(r) for r in map_lines]
    H, W = len(grid), len(grid[0])
    pos = None; face = None
    for r in range(H):
        for c in range(W):
            if grid[r][c] in DIRS:
                pos = (r, c); face = grid[r][c]; grid[r][c] = '.'
    vars_ = {}
    log = []
    count = [0]
    L = prog_lines
    ind = lambda s: len(s) - len(s.lstrip(' '))
    toks = lambda i: L[i].split()

    def read(t):
        if t in vars_: return vars_[t]
        if t == "true": return True
        if t == "false": return False
        if t.isdigit(): return int(t)
        raise Err("E_UNINITIALIZED")

    def front():
        d = DIRS[face]; return (pos[0] + d[0], pos[1] + d[1])
    def inb(p): return 0 <= p[0] < H and 0 <= p[1] < W

    def do_line(pc, fn):
        if count[0] >= LIMIT: raise Limit()
        count[0] += 1
        cur = [str(pc + 1)]
        try:
            res = fn(cur)
        except Err as e:
            cur.append(e.code); log.append(" ".join(cur)); raise
        log.append(" ".join(cur))
        return res

    def isthere(t, cur):
        cur.append("isThere")
        v = read(t)
        cur.append(fmt(v))
        if not isint(v) or v not in (0, 1, 2): raise Err("E_BAD_ARG")
        f = front()
        ch = grid[f[0]][f[1]] if inb(f) else '#'
        res = {0: ch == '.', 1: ch == '#', 2: ch == '@'}[v]
        cur.append(fmt(res))
        return res

    def evaluate(rhs, cur):
        if len(rhs) == 1: return read(rhs[0])
        if rhs[0] == "isThere": return isthere(rhs[1], cur)
        if rhs[0] == "not":
            v = read(rhs[1])
            if not isbool(v): raise Err("E_BAD_OPERAND")
            return not v
        op = rhs[1]
        eq = op in ("=", "<>")
        want = isint if op in ("+","-","*","<","<=",">",">=") else isbool
        l = read(rhs[0])
        if not eq and not want(l): raise Err("E_BAD_OPERAND")
        r = read(rhs[2])
        if eq:
            if type(l) is not type(r): raise Err("E_BAD_OPERAND")
            return (l == r) if op == "=" else (l != r)
        if not want(r): raise Err("E_BAD_OPERAND")
        return {"+": lambda: l + r, "-": lambda: l - r, "*": lambda: l * r,
                "<": lambda: l < r, "<=": lambda: l <= r, ">": lambda: l > r,
                ">=": lambda: l >= r, "and": lambda: l and r,
                "or": lambda: l or r}[op]()

    def simple(t, cur):
        nonlocal pos, face
        k = t[0]
        if k == "set":
            v = evaluate(t[3:], cur)
            if t[1] in vars_ and type(vars_[t[1]]) is not type(v):
                raise Err("E_TYPE_MISMATCH")
            vars_[t[1]] = v
        elif k == "print":
            cur.append("print"); v = read(t[1]); cur.append(fmt(v))
        elif k == "turn":
            cur.append("turn by"); v = read(t[2]); cur.append(fmt(v))
            if not isint(v) or v < 0: raise Err("E_BAD_ARG")
            for _ in range(v): face = LEFT[face]
        elif k == "step":
            cur.append("step forward"); v = read(t[2]); cur.append(fmt(v))
            if not isint(v) or v < 0: raise Err("E_BAD_ARG")
            for _ in range(v):
                f = front()
                if not inb(f) or grid[f[0]][f[1]] == '#': raise Err("E_BEDROCK_HIT")
                pos = f
        elif k == "mine":
            cur.append("mine here")
            if grid[pos[0]][pos[1]] != '@': raise Err("E_NO_GOLD")
            grid[pos[0]][pos[1]] = '.'

    def cond(t, cur):
        v = read(t[1])
        if not isbool(v): raise Err("E_NON_BOOL_CONDITION")
        return v

    def bend(i):
        j = i + 1
        while j < len(L) and ind(L[j]) > ind(L[i]): j += 1
        return j

    def block(s, e):
        pc = s
        while pc < e:
            t = toks(pc); be = bend(pc)
            if t[0] == "if":
                c = do_line(pc, lambda cur: cond(t, cur))
                if c: block(pc + 1, be)
                if be < e and toks(be)[0] == "else" and ind(L[be]) == ind(L[pc]):
                    ee = bend(be)
                    if not c:
                        do_line(be, lambda cur: None)
                        block(be + 1, ee)
                    pc = ee
                else:
                    pc = be
            elif t[0] == "while":
                while do_line(pc, lambda cur: cond(t, cur)):
                    block(pc + 1, be)
                pc = be
            else:
                do_line(pc, lambda cur, t=t: simple(t, cur))
                pc += 1

    try:
        block(0, len(L)); log.append("EOR")
    except Limit:
        log.append("INSTRUCTION_COUNT_LIMIT_EXCEEDED")
    except Err:
        log.append("EOR")
    return log
