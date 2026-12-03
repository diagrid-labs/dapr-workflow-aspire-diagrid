---
theme: default
layout: default
---

# Who is allowed to call whom

A workflow access policy is an allow-list over who may schedule which workflows and
activities. A call that matches no rule is refused. The caller is an application, not
a workflow, so the lever is which activities an application may reach.

```mermaid
%%{init: {'theme':'dark', 'flowchart': {'subGraphTitleMargin': {'top': 10, 'bottom': 6}}}}%%
flowchart LR
    W(Workflow) -->|allowed| A(Activity)
    W -.->|refused| B(Activity)

    classDef default stroke:#41bd9b,stroke-width:1px
    style B stroke:#dc3545
    linkStyle 0 stroke:#41bd9b,stroke-width:1px
    linkStyle 1 stroke:#dc3545,stroke-width:1px
```

**Use it when** a workflow crosses a team boundary and the question of who may start
or extend it stops being obvious.
