---
theme: default
layout: default
---

# Crash and recover

Every completed step is recorded outside the application. Kill the process mid-run and another one picks the workflow up where it stopped, replaying what is already done and continuing from there.

```mermaid
%%{init: {'theme':'dark', 'flowchart': {'subGraphTitleMargin': {'top': 10, 'bottom': 6}}}}%%
flowchart LR
    A(Activity) --> B(Activity) --> C(Activity)

    classDef default stroke:#41bd9b,stroke-width:1px
    style B stroke:#dc3545,stroke-width:2px
    style C stroke-dasharray:5 5
    linkStyle default stroke:#41bd9b,stroke-width:1px
```
