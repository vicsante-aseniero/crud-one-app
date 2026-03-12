**As a** development team member,
**I want** a standardized Gitflow branching strategy configured across all `vicsante-aseniero` organization repositories,
**So that** we have a consistent, predictable workflow for feature development, releases, and hotfixes that supports parallel workstreams and minimizes integration risk.

---

## Description

Set up the standard Gitflow branching model across all repositories:

| # | Repository | Purpose |
|---|-----------|---------|
| 1 | `vicsante-aseniero/crud-blog-app` | CRUD Blog Application |
| 2 | `vicsante-aseniero/crud-app` | CRUD One Application |
| 3 | `vicsante-aseniero/crud-two-app` | CRUD Two Application |

The implementation must include the full Gitflow branch structure (`main`, `develop`, `userstory/*`, `feature/*`, `release/*`, `hotfix/*`), branch protection rules, pull request policies, and CI/CD pipeline triggers aligned to each branch type.

---

  ### AC-1: Branch Structure
  

- [ ] Each repository has a `main` branch representing production-ready code.
- [ ] Each repository has a `develop` branch created from `main`, serving as the integration branch for ongoing development.
- [ ] Both `main` and `develop` branches exist and are visible in all three repositories.
- [ ] The default branch in GitHub is set to `develop` for each repository.
  

### AC-2: Branch Naming Conventions
  

- [ ] The following naming conventions are documented and enforced:
  - ****UserStory branches:**** `userstory/<work-item-id>-<short-description>` (e.g., `userstory/19900-user-auth`)
  - ****Feature branches:**** `feature/<work-item-id>-<short-description>` (e.g., `feature/19900-user-auth`)
  - ****Release branches:**** `release/<version>` (e.g., `release/1.2.0`)
  - ****Hotfix branches:**** `hotfix/<work-item-id>-<short-description>` (e.g., `hotfix/20100-fix-login-crash`)
  - ****Bugfix branches:**** `bugfix/<work-item-id>-<short-description>` (e.g., `bugfix/20050-null-check`)
- [ ] Branch naming convention rules are enforced via branch protection rules or a documented pre-commit/CI check.
  

### AC-3: Branch Protection Rules
  

- [ ] `main` branch protection is configured in all three repos with:
  - Require pull request before merging (minimum 1 approval).
  - Dismiss stale pull request approvals when new commits are pushed.
  - Require status checks to pass before merging.
  - Restrict direct pushes — no force pushes allowed.
  - Require linear history or merge commits only (no rebase to `main`).
- [ ] `develop` branch protection is configured in all three repos with:
  - Require pull request before merging (minimum 1 approval).
  - Require status checks to pass before merging.
  - No force pushes allowed.
- [ ] `release/*` branches are protected from force pushes once created.
  

### AC-4: Merge Strategy & Policies
  

- [ ] UserStory branches merge into `develop` via ****squash merge**** (to keep develop history clean).
- [ ] Feature branches merge into `develop` via ****squash merge**** (to keep develop history clean).
- [ ] Release branches merge into `main` via ****merge commit**** (to preserve release history).
- [ ] Release branches merge back into `develop` via ****merge commit**** after release.
- [ ] Hotfix branches merge into both `main` and `develop` via ****merge commit****.
- [ ] Pull request templates are created for each repo with sections for: summary, linked work item, testing performed, and checklist.
  

### AC-5: CI/CD Pipeline Integration
  

- [ ] CI pipeline (build + unit tests) triggers on:
  - Pull requests targeting `develop`.
  - Pull requests targeting `main`.
  - Pull requests targeting `release/*`.
- [ ] CD pipeline triggers are configured as follows:
  - ******`**develop**` **branch**** → auto-deploy to ****Development/QA**** environment on merge.
  - ******`**release/****_*_**` **_branch_**** **_→ deploy to_** ****_Staging/UAT_**** **_environment (manual or auto trigger)._**
  - ******`**main**` **branch**** → deploy to ****Production**** environment (manual approval gate required).
- [ ] Hotfix merges to `main` trigger the Production deployment pipeline with the appropriate approval gate.
- [ ] Pipeline status checks are registered as required checks in branch protection rules.
  

### AC-6: Repository-Specific Validations
  

#### `crud-blog-app`` (CRUD Blog Application)
- [ ] Gitflow branches are created and protected.
- [ ] CI/CD pipelines are configured and pass on both `main` and `develop`.
  

#### `crud-app` (CRUD One Application)
- [ ] Gitflow branches are created and protected.
- [ ] CI/CD pipelines are configured and pass on both `main` and `develop`.
  

#### `crud-two-app` (CRUD Two Application)
- [ ] Gitflow branches are created and protected.
- [ ] CI/CD pipelines are configured and pass on both `main` and `develop`.
  

### AC-7: Documentation & Team Onboarding
  

- [ ] A `CONTRIBUTING.md` file is added to each repository documenting:
  - The Gitflow branching model and branch lifecycle diagram.
  - Branch naming conventions.
  - Step-by-step instructions for creating feature, release, and hotfix branches.
  - Merge and PR policies.
- [ ] A team walkthrough or knowledge-sharing session is scheduled to onboard developers on the new workflow.
  

---

    
## Impact Analysis
  

- ****Repositories affected:**** 3 (All repositories)
- ****Teams impacted:**** All developers working on Vicsante-Aseniero organization
- ****Risk:**** Low — Gitflow is a well-established model; the main risk is disruption during the transition from the current workflow.
- ****Mitigation:**** Communicate the cutover date in advance, ensure `develop` is in sync with `main` before enabling protection rules, and provide the `CONTRIBUTING.md` guide.
  

---
  

## Definition of Done
  

- [ ] All three repositories have `main` and `develop` branches with protection rules active.
- [ ] Branch naming conventions are documented and enforced.
- [ ] PR templates are in place for all three repos.
- [ ] CI/CD pipelines are triggered correctly per branch type.
- [ ] `CONTRIBUTING.md` is merged into each repository.
- [ ] At least one successful end-to-end flow is demonstrated (feature → develop → release → main).
- [ ] Team has been onboarded via walkthrough or documentation review.
