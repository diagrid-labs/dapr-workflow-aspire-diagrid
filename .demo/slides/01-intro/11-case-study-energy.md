---
theme: default
layout: default
---

# From Argo to Dapr Workflow -> 3,000 pods to 100

**A global energy technology company** runs analytics on downhole wellbore data.

**Challenge:** each user query becomes a chain of computation steps that runs for
hours or days on Azure Kubernetes Service.

Bursts of users caused out-of-memory crashes and the team had to cap how many people could run jobs at once. Long jobs lost their progress.

**Solution:** Dapr Workflow now runs each job's steps and Dapr Actors hold the job state. Jobs survive pod moves, and the same workload runs on **about 100 pods instead of 3,000**.
