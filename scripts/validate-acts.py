"""Check the DemoTime acts in .demo/ without opening VS Code.

Run from the repo root:  python scripts/validate-acts.py

It checks that each act parses, that every action is a real DemoTime action, that no
action is macOS only and no command uses a shell-specific tool, that every file an act
points at exists, that every highlight anchor occurs exactly once in its target file,
that a focused terminal is one 00-setup creates, that autoExecute is explicit, and that
no scene focuses a terminal and then toggles the panel shut again.

It cannot tell you whether DemoTime behaves. Only a rehearsal does that: see
docs/rehearsal.md."""
import sys, os, glob, yaml

KNOWN = set("""openTerminal focusTerminal executeTerminalCommand sendKeybinding executeScript closeTerminal
waitForTimeout waitForInput pause
executeVSCodeCommand showInfoMessage setState zoomIn zoomOut zoomReset openWebsite enableZenMode disableZenMode
setPresentationView unsetPresentationView
copyToClipboard pasteFromClipboard copyFromSelection typeText pressEnter pressTab pressEscape pressBackspace pressDelete
pressArrowLeft pressArrowRight pressArrowUp pressArrowDown
open create save rename move copy deleteFile close closeAll
highlight selection positionCursor insert replace write format unselect delete
openSlide markdownPreview imagePreview showQR hideQR closePreview applyPatch snippet""".split())

BANNED_PREFIX = "macos."
BANNED_SUBSTR = ["curl", "powershell", "pwsh", "Invoke-RestMethod", "Invoke-WebRequest", ".sh ", ".ps1"]

root = os.getcwd()
problems, checked = [], 0


def scenes(doc):
    """The scenes that actually run.

    A scene marked `disabled: true` is skipped by DemoTime, so it is skipped here too.
    The acts use one as a placeholder for a slide somebody else is writing, and the
    placeholder has to be allowed to point at a file that does not exist yet.
    """
    return [sc for sc in doc.get("scenes", []) if not sc.get("disabled")]


for f in sorted(glob.glob(".demo/*.yaml")):
    try:
        doc = yaml.safe_load(open(f, encoding="utf-8"))
    except Exception as e:
        problems.append(f"{f}: YAML does not parse: {e}")
        continue
    for scene in scenes(doc):
        for mv in scene.get("moves", []):
            checked += 1
            a = mv.get("action")
            if a is None:
                problems.append(f"{f}: a move with no action in scene '{scene.get('title')}'")
                continue
            if a.startswith(BANNED_PREFIX):
                problems.append(f"{f}: '{a}' is macOS only, banned by the global constraints")
            elif a not in KNOWN:
                problems.append(f"{f}: unknown action '{a}' in scene '{scene.get('title')}'")
            cmd = mv.get("command", "")
            if a == "executeTerminalCommand":
                for b in BANNED_SUBSTR:
                    if b.strip().lower() in str(cmd).lower():
                        problems.append(f"{f}: command '{cmd}' uses a shell-specific tool ({b.strip()})")
                if str(cmd).startswith("aspire ") and "aspire run" not in str(cmd):
                    pass  # cd-before-aspire is checked below, per terminal
            p = mv.get("path")
            if p and not os.path.exists(os.path.join(root, p)):
                problems.append(f"{f}: path does not exist: {p}")
            # highlight/selection anchors must be findable, and unique
            for key in ("startPlaceholder", "endPlaceholder"):
                anchor = mv.get(key)
                if anchor and p:
                    text = open(os.path.join(root, p), encoding="utf-8").read()
                    n = text.count(anchor)
                    if n == 0:
                        problems.append(f"{f}: {key} not found in {p}: {anchor!r}")
                    elif n > 1:
                        problems.append(f"{f}: {key} occurs {n} times in {p}, must be unique: {anchor!r}")

    # every aspire command must be preceded by a cd in the same terminal
    seen_cd = set()
    for scene in scenes(doc):
        for mv in scene.get("moves", []):
            if mv.get("action") != "executeTerminalCommand":
                continue
            tid, cmd = mv.get("terminalId"), str(mv.get("command", ""))
            if cmd.startswith("cd MeridianJump/AppHost"):
                seen_cd.add(tid)
            elif cmd.startswith("aspire run") and tid not in seen_cd:
                problems.append(f"{f}: '{cmd}' runs in terminal '{tid}' with no preceding cd to MeridianJump/AppHost")


# --- post-review checks -------------------------------------------------
created_terminals = set()
setup = ".demo/00-setup.yaml"
if os.path.exists(setup):
    d = yaml.safe_load(open(setup, encoding="utf-8"))
    for sc in scenes(d):
        for mv in sc.get("moves", []):
            if mv.get("action") in ("executeTerminalCommand", "openTerminal") and mv.get("terminalId"):
                created_terminals.add(mv["terminalId"])

for f in sorted(glob.glob(".demo/*.yaml")):
    d = yaml.safe_load(open(f, encoding="utf-8"))
    for sc in scenes(d):
        moves = sc.get("moves", [])
        for i, mv in enumerate(moves):
            a = mv.get("action")
            # 1. focusTerminal followed by toggleTerminal hides the panel it just revealed
            if a == "focusTerminal" and i + 1 < len(moves):
                nxt = moves[i + 1]
                if nxt.get("action") == "executeVSCodeCommand" and "toggleTerminal" in str(nxt.get("command", "")):
                    problems.append(f"{f}: scene '{sc.get('title')}' focuses a terminal then toggles the panel, which hides it")
            # 2. every highlight needs both anchors; single-anchor behaviour is undocumented
            if a in ("highlight", "selection") and mv.get("startPlaceholder") and not mv.get("endPlaceholder"):
                problems.append(f"{f}: scene '{sc.get('title')}' has a {a} with startPlaceholder and no endPlaceholder")
            # 3. a focused terminal must have been created in 00-setup
            if a == "focusTerminal" and mv.get("terminalId") not in created_terminals:
                problems.append(f"{f}: focusTerminal targets '{mv.get('terminalId')}' which 00-setup never creates")
            # 4. autoExecute must be explicit; the docs contradict themselves on the default
            if a == "executeTerminalCommand" and "autoExecute" not in mv:
                problems.append(f"{f}: scene '{sc.get('title')}' runs a command with autoExecute unset")

print(f"checked {checked} moves across {len(glob.glob('.demo/*.yaml'))} act file(s)")
for p in problems:
    print("  PROBLEM:", p)
print("OK" if not problems else f"{len(problems)} problem(s)")
sys.exit(1 if problems else 0)
