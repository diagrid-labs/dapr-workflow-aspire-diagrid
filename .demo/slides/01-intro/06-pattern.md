---
theme: default
layout: default
---

# How it works

```mermaid
%%{init: {'theme':'dark', 'flowchart': {'subGraphTitleMargin': {'top': 10, 'bottom': 6}}}}%%
flowchart LR
    subgraph DIABOX[Diagrid]
      ENGINE(Workflow engine)
      STATE[(Workflow state)]
    end
    subgraph APPBOX[Your app]
      direction TB
      subgraph DET[deterministic]
        APP(Workflow code)
      end
      subgraph NONDET[non-deterministic]
        ACT(Activity code)
      end
    end
    APP <--> ENGINE
    ENGINE <--> STATE
    ENGINE --> ACT
    ACT --> SVC(Other services)
    ACT --> DB[(Databases)]

    classDef default stroke:#41bd9b,stroke-width:1px
    style APPBOX fill:none,stroke:#F0C75E,stroke-width:1px,rx:12,ry:12
    style DIABOX fill:none,stroke:#41bd9b,stroke-width:1px,rx:12,ry:12
    style DET fill:none,stroke:#F0C75E,stroke-width:1px,rx:12,ry:12
    style NONDET fill:none,stroke:#F0C75E,stroke-width:1px,rx:12,ry:12
    linkStyle default stroke:#41bd9b,stroke-width:1px
```
