# Rehearsing the DemoTime acts

The demo scenes in [`.demo/`](../.demo) have been driven by hand since 1 December. The slide scenes in front of them have not: they were written and checked without opening DemoTime, because the checks are automated and DemoTime is driven through the VS Code editor. This is the pass that finds out whether the whole run works.

Do it on Windows first, then on the Mac.

## What was already checked, so you can skip it

- Every request in [`http/`](../http) was sent against the live app and returned what the README says.
- Every `aspire` command an act runs was run by hand, including demo 4's stop and start.
- A script checked that each act parses, that every action it uses is a real DemoTime action, that no action is macOS only, that no command uses a shell-specific tool, and that every file an act points at exists.

None of that proves DemoTime behaves. That is what is left.

## Before you start

1. Open the repo in VS Code and accept both recommended extensions, or install `eliostruyf.vscode-demo-time` and `humao.rest-client` by hand.
2. Check the Diagrid CLI is logged in: `diagrid login`.

## The pass

Run all ten acts in the order they are numbered, starting with `00-setup`. `01-intro`, `07-demo6-access-policies`, `08-closing` and `09-reset` are the ones nobody has run at all.

Run them with `USE_DIAGRID` unset, so all six demos go against the `meridian-jump` project on Diagrid. That has to happen before this work merges, because CI runs the demos on open source Dapr only and never checks that side.

For each act, the question is the same: does every scene do what its title says? Specifically:

- Does the file open?
- When a scene reveals the terminal, does it focus the one running the app rather than opening an empty one?
- Does the demo produce the output the README's section for it describes?

### `00-setup`

The act creates three terminals: `aspire-run` for the application, `aspire-logs` for the engineering log follow, and `aspire-cmd` for demo 4's stop and start. Check all three appear and are named.

`aspire-logs` is the one the demos reveal. It runs `aspire logs engineering -t -f`. Confirm it streams activity lines once a demo is running, because `aspire run` itself prints only a status table and no application logs. That command form is the one `demo-4-crash-and-recover.md` records from an earlier verified run; the follow was not re-run while these acts were written.

If a later act opens a new empty terminal instead of focusing the running one, a terminal name is the reason.

It then opens the dashboard at `http://localhost:15301`. Two things can go wrong. The port was the same across four runs on the machine the acts were written on but was never checked anywhere else, so if nothing opens, use the URL `aspire run` printed and say so, because the act hardcodes it. And the dashboard asks for a browser token the first time: the printed URL carries it, a bare `http://localhost:15301` does not. Log in once here, or demo 4's deep link to the console page lands on a login screen in front of the audience.

Do not go on until `engineering` and `navigation` both show `Running`.

### `05-demo4-crash`

This is the act to rehearse properly, and the only one with a timing problem.

The act opens the dashboard Console logs page before the jump starts and leaves it open through the stop. That is deliberate, and it is the variant [`demo-4-crash-and-recover.md`](demo-4-crash-and-recover.md) lists under "Not tried": the verified run opened that page after the stop instead. Watching it live is what has not been done.

Send the POST, watch the console for `Commander Lindqvist brings the warp core up`, then advance the act so it runs the stop. On a timed run the line existed 2.4 seconds after the POST and the stop landed at 3.9 seconds. That run found the line by polling `aspire logs`, not by a person reading the dashboard, so the page may show it later than that.

Afterwards the console should hold the course plotted once and the warp core charged twice, in one scrollback. That is the whole demo. If the page clears on the restart, or the line arrives too late to act on, say so: the fallback is to run `aspire logs engineering -t -f -n 1` in a third terminal as your cue, started before the POST, with the dashboard still being what the audience sees.

### `06-demo5-multiapp`

Worth knowing rather than rehearsing: if `navigation` is stopped, this demo sits at `RUNNING` with `error: null` and nothing says why. Start `navigation` and the same run finishes on its own about 20 seconds later, so a stall mid-demo is recoverable without starting over.

### Demo 6, access policies

The policy is a prerequisite, not part of the demo's own flow. Apply it before the stream rather
than live if you would rather not wait on camera: it reports `processing` before `ready`, and
sending the requests while it is still processing proves nothing either way. The act types the
command without running it, so you can skip that scene when it is already applied.

Check demo 5 still completes once the policy is on. It is the allowed path in demo 6's own story,
so if it stops working both demos go at once.

This is the one demo that does not run with `USE_DIAGRID=false`.

**Afterwards, decide what happens to the policy.** Leaving it applied costs nothing at run time,
but demo 5 then depends on something that is in no AppHost and no CI, so anyone who clones the repo
and runs demo 5 against a fresh project gets different behaviour from yours. To remove it:

```bash
diagrid workflow access-policy delete navigation-activities --project meridian-jump
```

### The console scene at the end of every act

Each demo act now finishes on a Diagrid console page, and demo 1 opens with the apps page. The way this fails in front of an audience is a login screen, so the first thing to confirm is that logging in during `00-setup` carries through to all of them.

Then check the content. Each page should list runs for its workflow, including the one you just drove. Demo 5 closes on the workflow list opened with `?window=all`, which should hold every name the demos ran. An empty page means the console had not caught up when you looked; note how long it took, because that wait happens on camera.

Do not expect the officer's name here. Activity inputs and outputs are withheld at the organization's data-sharing level. If the console does show them, the sharing level was raised and `docs/demo-5-multi-app.md` is out of date.

### The slides

The slide scenes are the new part and nothing automated covers how they look. Three things to watch.

**Every mermaid diagram.** Nine of them, across eight slides: the pattern slide in `01-intro`, one per demo including demo 6, and **two** on the versioning slide, which is the densest slide in the deck. Demo 6's is the newest and the least looked at. They were checked by reading them against mermaid's grammar, not by rendering them, because DemoTime is driven through the editor and the renderer could not be reached from the automated checks. A diagram that fails renders an error box on the slide. Look at all nine.

**The handover from the last slide to the first demo scene.** Presentation view hides the tabs, the sidebar and the panel. Every act that opens slides hands the editor chrome back at its first demo scene, and `09-reset` does the same before it sends Ctrl+C. If a demo starts with no Send Request lens above the request, or demo 4 cannot reach the `aspire-cmd` terminal, that handover is the reason.

**Export a PDF before the stream.** DemoTime has an `Export slides to PDF` command. The deck lives in VS Code and Mark presents his half from this screen, so without an export a screen share or editor failure takes out the opening as well as the demos. The PDF is the fallback the deck otherwise does not have.

**The two placeholders, which are a trap.** The bio scene in `01-intro` and the resources scene in `08-closing` are `disabled: true` and point at files that do not exist yet. DemoTime does not show a disabled scene in the UI at all, so once you write `02-bio.md` and `02-links.md` you must also set `disabled: false` on their scenes. Forget that and the deck opens with no bio and closes with no call to action, silently, with the validator still green and nothing in the act list to remind you.

## When you are done

Write down anything that did not behave, per act. An act that needs a different anchor or an extra scene is a small change; an act that cannot work the way it is written is worth knowing about well before 9 December.
