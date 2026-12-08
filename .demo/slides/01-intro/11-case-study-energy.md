---
theme: default
layout: default
---

# From 3,000 pods to 100

**A global energy technology company** runs analytics on downhole wellbore data.

**Challenge:** each user query becomes a chain of computation steps that runs for
hours or days on Azure Kubernetes Service. On Argo Workflows every step ran in its
own pod, so bursts of users caused out-of-memory crashes and the team had to cap
how many people could run jobs at once. Long jobs lost their progress whenever
Kubernetes moved a pod.

Dapr Workflow now runs each job's steps and Dapr Actors hold the job state, inside
the application's own pods. Jobs survive pod moves, and the same workload runs on
**about 100 pods instead of 3,000**.
