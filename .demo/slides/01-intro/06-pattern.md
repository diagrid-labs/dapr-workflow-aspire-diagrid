---
theme: default
layout: default
---

# How it works

```mermaid
%%{init: {'theme':'dark'}}%%
flowchart LR
    APP(Your app<br/>workflow code) <--> ENGINE(Workflow engine)
    ENGINE <--> STATE[(State)]
    ENGINE --> ACT(Activities)

    classDef default stroke:#41bd9b,stroke-width:2px
    linkStyle default stroke:#41bd9b,stroke-width:1px
```

The workflow calls activities. The engine records every call and every result.

Replay the recording and the workflow arrives back where it was, on any machine.
