---
theme: default
layout: default
---

# Multi-app workflows

A workflow can schedule an activity inside a different application, then carry on
with its own. Activities are addressed by name, so the call names the app it should
run in. Two applications, two identities, one run.

```mermaid
%%{init: {'theme':'dark', 'flowchart': {'subGraphTitleMargin': {'top': 6, 'bottom': 2}, 'nodeSpacing': 25, 'rankSpacing': 35}}}%%
flowchart LR
    subgraph APPA[App A]
      direction LR
      W(Workflow)
      B(Activity) --> C(Activity)
    end
    subgraph APPB[App B]
      direction LR
      A(Activity)
    end
    W -.->|TargetAppId| A
    A --> B

    classDef default stroke:#41bd9b,stroke-width:1px
    style APPA fill:none,stroke:#F0C75E,stroke-width:1px,rx:12,ry:12
    style APPB fill:none,stroke:#F0C75E,stroke-width:1px,rx:12,ry:12
    linkStyle default stroke:#41bd9b,stroke-width:1px
```

**Use it when** a step belongs to another team, another codebase or another
deployment: the work goes where it lives, and the run stays in one place.
