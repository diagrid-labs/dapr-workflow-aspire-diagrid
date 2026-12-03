---
theme: default
layout: default
---

# Multi-app workflows

A workflow can schedule an activity inside a different application, then carry on
with its own. Activities are addressed by name, so the call names the app it should
run in. Two applications, two identities, one run.

```mermaid
%%{init: {'theme':'dark', 'flowchart': {'subGraphTitleMargin': {'top': 10, 'bottom': 6}}}}%%
flowchart LR
    W(Workflow) -.->|other app| A(Activity) --> B(Activity) --> C(Activity)

    classDef default stroke:#41bd9b,stroke-width:1px
    style A stroke:#F0C75E
    linkStyle default stroke:#41bd9b,stroke-width:1px
```

**Use it when** a step belongs to another team, another codebase or another
deployment: the work goes where it lives, and the run stays in one place.
