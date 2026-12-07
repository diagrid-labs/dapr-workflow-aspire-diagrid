---
theme: default
layout: default
---

# The problem

A business process spans several services. Then one of them dies halfway.

```mermaid
%%{init: {'theme':'dark'}}%%
flowchart LR
    A(A) --> B(B) --> C(C)

    style A stroke:#41bd9b,stroke-width:2px
    style B stroke:#dc3545,stroke-width:2px
    style C stroke:#6c757d,stroke-width:2px,stroke-dasharray:5 5

    linkStyle 0 stroke:#41bd9b,stroke-width:1px
    linkStyle 1 stroke:#6c757d,stroke-width:1px
```

- The work is half done, and nothing knows how far it got
- A retry runs the steps that already succeeded a second time
- The state of the process is smeared across services, logs and queues
