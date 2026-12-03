---
theme: default
layout: default
---

# Crash and recover

Every completed step is recorded outside the application. Kill the process mid-run
and another one picks the workflow up where it stopped, replaying what is already
done and continuing from there. A step that was in flight runs again, which is why
an activity has to be safe to repeat.

