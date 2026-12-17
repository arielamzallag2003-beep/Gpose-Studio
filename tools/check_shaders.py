# check_shaders.py — compiles the plugin's HLSL without the game.
# The plugin compiles its shaders at runtime via D3DCompiler, so a syntax error
# only surfaces when you enter GPose. This extracts the HLSL const strings from
# plugin/src/GpuRenderer.cs and runs them through fxc with the same targets,
# turning that into a desk check.
#
#   python tools/check_shaders.py                    # compile, report errors
#   python tools/check_shaders.py --asm out/         # also emit disassembly
#   python tools/check_shaders.py --asm a/ --base b/ # prove a refactor is a no-op
#   python tools/check_shaders.py --out dir/         # build step: emit .cso only
#   python tools/check_shaders.py --out dir/ --fast  # /Od: about a minute, unoptimised
#
# --out is what the csproj calls. The PS entry takes ~90s to compile, so doing it
# at build time instead of on the first GPose frame is the difference between a
# minute-plus freeze and none.
#
# The --base compare answers "did I change what the shader computes?" by diffing
# the optimized opcode sequence and the set of constant-buffer slots read. A pure
# refactor keeps both identical; only register allocation may move.
import glob, hashlib, os, re, subprocess, sys, time

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "plugin", "src", "GpuRenderer.cs")

# const string name -> entry points to build from it. The main pixel shader is built as
# its passes: the same entry, PS, with PASS defined, each into its own Hlsl_PS<n>.cso. The
# optimiser's time grows much faster than the code it is handed, so four quarters compile
# in parallel in a fraction of the time the whole did (the passes are explained in the HLSL).
PASS_COUNT = 5
SHADERS = {
    "Hlsl": [("VS", "vs_5_0")] + [("PS%d" % k, "ps_5_0") for k in range(PASS_COUNT)]
            + ([("PS", "ps_5_0")] if "--single" in sys.argv else []),   # the unsplit reference
    "BloomHlsl": [("BrightPS", "ps_5_0"), ("BlurPS", "ps_5_0"),
                  ("GodrayPS", "ps_5_0"), ("HaloMaskPS", "ps_5_0"),
                  ("InkPS", "ps_5_0"), ("DepthCopyPS", "ps_5_0"),
                  ("ShrinkPS", "ps_5_0")],
}

def find_fxc():
    hits = glob.glob(r"C:\Program Files (x86)\Windows Kits\10\bin\*\x64\fxc.exe")
    if not hits:
        sys.exit("fxc.exe not found — install the Windows 10/11 SDK")
    return sorted(hits)[-1]

def extract(src, name):
    """Pull one `const string NAME = @"..."` verbatim string out of the C#."""
    start = re.search(r'const\s+string\s+%s\s*=\s*@"' % name, src)
    if not start:
        sys.exit("could not find const string " + name)
    i, out = start.end(), []
    while i < len(src):
        if src[i] == '"':
            if src[i + 1:i + 2] == '"':      # "" is an escaped quote
                out.append('"')
                i += 2
                continue
            return "".join(out)              # unescaped quote ends the literal
        out.append(src[i])
        i += 1
    sys.exit("unterminated string " + name)

def check_quotes(src):
    """Warn about a bare " inside the HLSL verbatim strings.

    A single unescaped double-quote silently ENDS the C# @"..." literal, so the
    shader is truncated and fxc reports only 'unexpected end of file' hundreds of
    lines later. Catching it here names the real problem. (Inside a verbatim string
    a literal quote must be doubled: "".)
    """
    bad = 0
    for name in SHADERS:
        start = re.search(r'const\s+string\s+%s\s*=\s*@"' % name, src)
        if not start:
            continue
        i, line = start.end(), 1
        while i < len(src):
            ch = src[i]
            if ch == '"':
                if src[i + 1:i + 2] == '"':
                    i += 2
                    continue
                break                      # legitimate terminator
            if ch == '\n':
                line += 1
            i += 1
        # If the literal ends well before the C# closing `";`, a stray quote cut it.
        tail = src[i:i + 3]
        if not tail.startswith('";'):
            print("  WARNING: %s literal ends at line %d without a closing \";  "
                  "— likely a stray double-quote in a comment" % (name, line))
            bad += 1
    return bad

def check_layout(asm, cs_src):
    """Verify the C# Params struct still matches the HLSL cbuffer field-for-field.

    The two are mapped purely by position with no compile-time check, so inserting
    a field on one side silently shifts every parameter after it -- the shader
    reads garbage and nothing errors. fxc's reflection lists the authoritative
    HLSL offset of every field, so we can compare it against the C# layout.
    """
    blk = asm[asm.index("cbuffer P"):asm.index("// }")]
    hlsl = [(m.group(2), int(m.group(3)), m.group(1)) for m in
            re.finditer(r"//\s+(int|float|float4)\s+(\w+)(?:\[\d+\])?;\s+// Offset:\s+(\d+)", blk)]

    # Anchored on declarations, not on comments. The public export strips comments,
    # and a checker that located the struct by its prose stopped finding it there --
    # so the one tree that most needs verifying was the one it could not verify.
    body = cs_src[cs_src.index("public unsafe struct Params"):
                  cs_src.index("struct BloomParams")]
    cs, off = [], 0
    for m in re.finditer(r"public\s+(int|float)\s+(\w+)\s*;|public fixed float (\w+)\[(\d+)\]", body):
        if m.group(3):                      # fixed buffer, e.g. Elem[160]
            cs.append((m.group(3), off, "float4"))
            off += int(m.group(4)) * 4
        else:
            cs.append((m.group(2), off, m.group(1)))
            off += 4

    if len(hlsl) != len(cs):
        print("  LAYOUT: field count differs — HLSL %d, C# %d" % (len(hlsl), len(cs)))
        return 1
    bad = [(h, c) for h, c in zip(hlsl, cs) if h[1] != c[1] or h[2] != c[2]]
    for h, c in bad[:8]:
        print("  LAYOUT MISMATCH: HLSL %s @%d %s vs C# %s @%d %s"
              % (h[0], h[1], h[2], c[0], c[1], c[2]))
    if bad:
        return 1
    # A D3D11 constant buffer's total byte size must be a multiple of 16, or
    # CreateBuffer fails at runtime with E_INVALIDARG. The struct<->cbuffer offsets
    # can agree perfectly and still trip this, so check it explicitly.
    if off % 16 != 0:
        print("  LAYOUT: cbuffer is %d bytes, NOT a multiple of 16 — CreateBuffer will "
              "fail (E_INVALIDARG). Pad by %d more bytes." % (off, 16 - off % 16))
        return 1
    print("  layout OK: %d fields, %d bytes (16-aligned), offsets match C# exactly"
          % (len(cs), off))
    return 0

def opcodes(asm):
    """Instruction mnemonics only — the shape of the program, minus register names."""
    return [l.strip().split(" ")[0] for l in asm.splitlines()
            if l.strip() and not l.startswith("//")]

def cbuf_reads(asm):
    """Every constant-buffer slot+component read, with how often. This is what
    catches a parameter accidentally rewired to a different slot."""
    hits = {}
    for m in re.findall(r"cb0\[\d+\]\.[xyzw]+", asm):
        hits[m] = hits.get(m, 0) + 1
    return hits

argv = sys.argv[1:]
# fxc's OPTIMIZER is essentially the entire cost of this step. Measured on the main PS:
#
#     /Od      66 s    66199 instruction slots
#     /O0    2164 s    36087
#     /O3    ~1560 s   35814         (what a normal build paid; read off the shipped .asm)
#
# That was one shader. Grown by late 2026 it passed an hour, and it is now four passes
# compiled side by side: /O3 for all four in about 6.5 minutes, /Od in about 20 seconds.
#
# /Od is not a lower optimisation level, it is no optimiser at all, and it is the only
# setting that does not pay. The bytecode is 1.8x longer statically, but most of this
# shader is branches that are switched off, and since the preview became a snapshot the
# thing runs a handful of times per plate rather than sixty times a second -- so a longer
# shader costs almost nothing where it used to cost everything.
#
# Not the default: a build someone else runs should still be optimised. This is for the
# edit-build-look loop, where thirty minutes a try is the thing stopping the work.
fast = "--fast" in argv
opt_flag = "/Od" if fast else "/O3"
outdir = argv[argv.index("--asm") + 1] if "--asm" in argv else None
basedir = argv[argv.index("--base") + 1] if "--base" in argv else None
csodir = argv[argv.index("--out") + 1] if "--out" in argv else None

fxc = find_fxc()
src = open(SRC, encoding="utf-8").read()
check_quotes(src)
work = csodir or outdir or os.path.join(ROOT, "tools", ".shadercheck")
os.makedirs(work, exist_ok=True)
# Always emit disassembly for the main PS -- the layout check reads it, and we
# want a bad C#<->HLSL mapping to fail the build, not ship.
want_asm = True

def fxc_cmd(entry, target, path, cso_path, asm_path):
    """PS<n> is the main shader's pass n: entry PS with PASS defined."""
    m = re.match(r"^PS(\d)$", entry)
    real, defs = (("PS", ["/D", "PASS=" + m.group(1)]) if m else (entry, []))
    return [fxc, "/nologo", opt_flag, "/T", target, "/E", real] + defs + [path, "/Fo", cso_path, "/Fc", asm_path]

# Stale bytecode from before the split would be embedded alongside the passes.
for old in (() if "--single" in argv else ("Hlsl_PS.cso", "Hlsl_PS.asm")):
    try:
        os.remove(os.path.join(work, old))
    except OSError:
        pass

failures, compared = 0, 0
for const_name, entries in SHADERS.items():
    hlsl = extract(src, const_name)
    path = os.path.join(work, const_name + ".hlsl")
    if const_name == "Hlsl" and fast:
        print("  (--fast: %s, unoptimised -- do not ship this build)" % opt_flag)
    open(path, "w", encoding="utf-8").write(hlsl)
    print("%s: %d lines" % (const_name, len(hlsl.splitlines())))

    # The HLSL lives inside GpuRenderer.cs, and MSBuild keys this step to that whole
    # FILE -- so editing any C# in it triggered a full recompile of a shader whose text
    # had not changed. The main PS takes many minutes, so that was the single biggest
    # cost of routine work. Hash the extracted HLSL instead: if it is byte-identical to
    # what produced the existing bytecode, reuse it.
    #
    # The layout check below still runs against the cached disassembly, which is the
    # part that matters -- a C# struct edit with unchanged HLSL is exactly the case that
    # breaks the positional cbuffer mapping, and it is still caught.
    # The flag is part of the cache key, or a --fast build leaves unoptimised .cso files
    # behind and the next release build sees a matching hash and ships them -- the same
    # silent-stale-bytecode trap the MSBuild Inputs/Outputs check once set. Only --fast
    # perturbs it, so the optimised digest keeps its old value and an existing cache is
    # not thrown away just for adding the option. Either direction still recompiles,
    # which is the part that matters.
    #
    # Per entry, not per string: each pass of the main shader is keyed to its OWN
    # preprocessed text (#line markers dropped, so lines added elsewhere do not count), and
    # so an edit inside one pass -- or a helper fenced to it -- recompiles that pass alone,
    # not the two that hold the background engine and take a quarter of an hour each.
    def entry_digest(entry):
        text = hlsl
        m = re.match(r"^PS(\d)$", entry)
        if const_name == "Hlsl" and entry != "VS":
            pp = os.path.join(work, "%s_%s.pp" % (const_name, entry))
            subprocess.run([fxc, "/nologo", "/P", pp] + (["/D", "PASS=" + m.group(1)] if m else []) + [path],
                           capture_output=True)
            try:
                raw = open(pp, "rb").read().replace(b"\x00", b"").decode("utf-8", "replace")
                text = "\n".join(l for l in raw.splitlines() if not l.lstrip().startswith("#line"))
            except OSError:
                pass
        return hashlib.sha256((opt_flag + "|" + entry + "|" + text).encode("utf-8")).hexdigest()

    digests = {e: entry_digest(e) for e, _ in entries}

    def stamp_of(entry):
        return os.path.join(work, "%s_%s.hash" % (const_name, entry))

    def cached(entry):
        try:
            return open(stamp_of(entry)).read().strip() == digests[entry]
        except OSError:
            return False

    # Every entry that needs compiling starts at once, one fxc each: fxc uses one core, and
    # the passes are the long poles, so the build takes as long as the slowest of them.
    jobs = {}
    for entry, target in entries:
        cso_path = os.path.join(work, "%s_%s.cso" % (const_name, entry))
        asm_path = os.path.join(work, "%s_%s.asm" % (const_name, entry))
        if cached(entry) and os.path.exists(cso_path) and os.path.exists(asm_path):
            continue
        try:
            os.remove(stamp_of(entry))       # until it compiles again, it is not current
        except OSError:
            pass
        # Output to a file, not a pipe: a pipe nobody is reading yet fills with warnings and
        # stalls that compile until the ones before it in the list are done.
        log = open(os.path.join(work, "%s_%s.log" % (const_name, entry)), "w+", encoding="utf-8", errors="replace")
        jobs[entry] = (time.time(), subprocess.Popen(fxc_cmd(entry, target, path, cso_path, asm_path),
                                                     stdout=log, stderr=subprocess.STDOUT, text=True), log)
    took = {}
    while len(took) < len(jobs):                     # each one's own time, as it finishes
        for e, (t0, pr, _) in jobs.items():
            if e not in took and pr.poll() is not None:
                took[e] = time.time() - t0
        if len(took) < len(jobs):
            time.sleep(0.25)

    for entry, target in entries:
        cso_path = os.path.join(work, "%s_%s.cso" % (const_name, entry))
        asm_path = os.path.join(work, "%s_%s.asm" % (const_name, entry))
        if entry not in jobs:
            ok = True
            print("  [skip] %-12s %s  (unchanged)" % (entry, target))
        else:
            t0, proc, log = jobs[entry]
            log.seek(0)
            out = log.read()
            log.close()
            ok = proc.returncode == 0
            failures += 0 if ok else 1
            print("  [%s] %-12s %s  %ds" % ("OK  " if ok else "FAIL", entry, target, took[entry]))
            for line in (out or "").splitlines():
                if "error" in line.lower() or "warning" in line.lower():
                    print("         " + line.strip())
        if not ok:
            # No bytecode left behind a shader that did not compile. The build embeds
            # whatever .cso it finds, and nothing at runtime can tell an old one from a
            # current one, so a stale file ships against HLSL and a C# struct it no longer
            # matches. With none, the plugin compiles the current text at runtime instead.
            try:
                os.remove(cso_path)
            except OSError:
                pass

        # The main PS carries the full cbuffer; use it to police the C# mapping.
        if ok and const_name == "Hlsl" and entry == "PS0" and os.path.exists(asm_path):
            bad_layout = check_layout(open(asm_path).read(), src)
            failures += bad_layout
            if bad_layout:
                # Same reasoning: a shader whose cbuffer disagrees with the C# struct reads
                # every value from the wrong place, and is worse than no bytecode at all.
                ok = False
                try:
                    os.remove(cso_path)
                except OSError:
                    pass

        # Only stamped once it compiled (and, for PS0, its layout checked), so a failed
        # build never marks itself current.
        if ok and entry in jobs:
            try:
                open(stamp_of(entry), "w").write(digests[entry])
            except OSError:
                pass

        # Compare against a previous run to prove a refactor changed nothing.
        base_asm = os.path.join(basedir, "%s_%s.asm" % (const_name, entry)) if basedir else None
        if ok and base_asm and os.path.exists(base_asm):
            compared += 1
            new, old = open(asm_path).read(), open(base_asm).read()
            same_ops = opcodes(new) == opcodes(old)
            same_cb = cbuf_reads(new) == cbuf_reads(old)
            print("         opcodes %s, cbuffer reads %s"
                  % ("SAME" if same_ops else "CHANGED",
                     "SAME" if same_cb else "CHANGED"))
            if not (same_ops and same_cb):
                failures += 1

print()
if failures:
    print("%d problem(s)" % failures)
elif compared:
    print("all shaders compiled; %d compared, no behaviour change" % compared)
else:
    print("all shaders compiled")
sys.exit(1 if failures else 0)
