---
theme: default
layout: default
---

# Crash and recover

Every completed step is recorded outside the application. Kill the process mid-run
and another one picks the workflow up where it stopped, replaying what is already
done and continuing from there. A step that was in flight runs again, which is why
an activity has to be safe to repeat.

```mermaid
%%{init: {'theme':'dark', 'flowchart': {'subGraphTitleMargin': {'top': 10, 'bottom': 6}}}}%%
flowchart LR
    A(Activity) --> B(Activity) --> X(( )) -.-> B2(Activity) --> C(Activity)

    classDef default stroke:#41bd9b,stroke-width:1px
    style A stroke-dasharray:5 5
    style X stroke:#dc3545,stroke-width:2px
    linkStyle default stroke:#41bd9b,stroke-width:1px
```
