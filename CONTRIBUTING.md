# Contributing Guide (Gitflow for Vicsante-Aseniero Org)

This guide defines the standardized Gitflow workflow for all repositories in the Vicsante-Aseniero organization and is aligned with [.github/gitflow-setup.md](.github/gitflow-setup.md:1). Default branch is `develop`; production branch is `main`.

---

## TL;DR
- Create branch from `develop` (or `main` for hotfix) using the naming rules below.
- Develop, keep commits scoped; run format/lint/tests locally.
- Open PR using [.github/pull_request_template.md](.github/pull_request_template.md:1) → target `develop` (or `main`/`release/*` as specified).
- Required: 1 approval, required checks `build` and `tests` must pass; no force pushes; keep history linear on `main`.
- Merging: user-story/feature squash into `develop`; release merges (merge commit) to `main` then back to `develop`; hotfix merges (merge commit) to `main` and `develop`.

---

## Gitflow Model

```mermaid
flowchart TD
  main --> release[release/x.y.z]
  develop --> userstory[userstory/<id>-desc]
  develop --> feature[feature/<id>-desc]
  userstory --> develop
  feature --> develop
  release --> main
  release --> develop
  hotfix[hotfix/<id>-desc] --> main
  hotfix --> develop
```

Branches: `main` (production), `develop` (integration), `userstory/*`, `feature/*`, `release/*`, `hotfix/*`, `bugfix/*`.

---

## Branch Types and Naming
- `userstory/<work-item-id>-<short-description>` (e.g., `userstory/19900-auth`)
- `feature/<work-item-id>-<short-description>` (e.g., `feature/19900-auth`)
- `bugfix/<work-item-id>-<short-description>` (e.g., `bugfix/20050-null-check`)
- `release/<version>` (e.g., `release/1.2.0`)
- `hotfix/<work-item-id>-<short-description>` (e.g., `hotfix/20100-login-crash`)

Enforcement: follow naming on creation; protection/pipeline checks will block non-conforming branches where configured.

---

## Workflow by Branch Type
- **User-story / Feature / Bugfix**
  - Base: `develop`
  - Target: `develop`
  - Merge: **squash merge**
  - Delete branch after merge.

- **Release**
  - Base: `develop` when feature set for version is ready.
  - Targets: `main` (release) then `develop` (back-merge)
  - Merge: **merge commit** to `main`; **merge commit** back to `develop`.
  - No force pushes once created.

- **Hotfix**
  - Base: `main`
  - Targets: `main` and `develop`
  - Merge: **merge commit** into both.

---

## Pull Requests
- Template: use [.github/pull_request_template.md](.github/pull_request_template.md:1) (summary, linked work item, testing, checklist).
- Approvals: minimum 1 approval; dismiss stale approvals when new commits are pushed.
- Required checks: `build`, `tests` must pass before merge; status checks are required.
- Force pushes: disallowed on protected branches.
- History: `main` requires linear history or merge-commit-only per policy.

### Branch protection expectations
- `main`: PR required (≥1 approval), required checks (`build`, `tests`), dismiss stale approvals, no force pushes, linear history or merge-commit-only.
- `develop`: PR required (≥1 approval), required checks (`build`, `tests`), no force pushes.
- `release/*`: protected from force pushes once created; PRs recommended with required checks before merge.
- Scope: keep PRs focused and reasonably sized; include testing evidence.

---

## CI/CD Expectations
- CI (build + unit tests) runs on PRs targeting `develop`, `main`, `release/*` and must pass (`build`, `tests`).
- CD mapping on merge:
  - `develop` → auto deploy to Development/QA.
  - `release/*` → deploy to Staging/UAT (manual or auto trigger per repo policy).
  - `main` → deploy to Production (manual approval gate required).
  - Hotfix merges to `main` trigger Production deployment with required approval.

---

## Code Style and Quality
- **.NET**: run `dotnet format` and ensure analyzers are clean before PR.
- **Angular**: run `npm run lint` (eslint) and `npm run format`/Prettier before PR.
- Tests: run affected unit/integration tests where applicable; include results in PR.

---

## Commits and Work Item Linking
- Use clear, conventional commit messages; include work item ID in branch name and optionally in commit subject/body.
- One logical change per commit; avoid unrelated changes.

---

## Environment Targets
| Branch | Environment | Notes |
| --- | --- | --- |
| `develop` | Development / QA | Auto deploy on merge |
| `release/*` | Staging / UAT | Manual or auto per repo policy |
| `main` | Production | Manual approval gate required |

---

## Backporting / Hotfix Flow
1) Create `hotfix/<id>-<desc>` from `main`.
2) Fix, test, open PRs to `main` **and** `develop` (merge commit).
3) Ensure `build` and `tests` checks are green; obtain approval; merge.
4) Confirm Production deployment executed; verify back-merge into `develop`.

---

## FAQ
- **Can I rebase a PR branch?** Yes before opening PR; after approvals, prefer adding commits or using squash at merge per policy.
- **When to cut a release branch?** When the version scope is code-complete in `develop` and ready for stabilization/testing.
- **What if a check is flaky?** Re-run checks; if persistently flaky, document in PR and coordinate with maintainers before merging.
