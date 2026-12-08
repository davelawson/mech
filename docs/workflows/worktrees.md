# Worktree workflow

Read this only when creating or working in a worktree, reviewing a branch, or handling its pull request. The main-checkout rules remain in [AI.md](../../AI.md). User instructions and existing authorization take precedence; an already explicit working-mode choice needs no repeat question.

## Branch and pull request authority

You have full control of git in this worktree on any branch other than `main` or `master`: create and switch branches, commit, amend, rebase, push those branches and open pull requests. Commit as you go. Force-push only branches you created, with `--force-with-lease`. Never commit on, push to or rewrite `main` or `master`, and leave other worktrees, the main checkout and branches you didn't create alone. Merge a pull request only when the user asks you to, and only your own, when it isn't a draft. CI checks never block a merge: don't wait for pending checks, and merge even when checks have failed, then say which ones failed. Always squash-merge it so it lands on `main` as a single commit: `gh pr merge <number> --squash --subject "<PR title> (#<number>)"`, or the squash method of the pull request merge tool with the same title, keeping GitHub's default body (the branch's commit messages). Don't squash or rewrite the branch yourself to get there, and don't use `--delete-branch`, which fails in a worktree. The same hook blocks commits and pushes to `main` or `master` here.

## Task steps

1. **Brief first.** Before any other work (reading code to understand the request is fine), rewrite the user's request as a brief: the goal, the acceptance criteria for this task, and what is out of scope. Make each criterion specific and checkable. List only criteria specific to this task; the standing criteria below apply to every task. Wait for explicit acceptance; if changed, post the revised brief and wait again. The accepted brief is the source of truth for the work, the review and the pull request.
2. Do the work. When it is done, the covering test groups must pass (see [test policy](../testing/groups.md)).
3. **Review on Sol.** Have the change reviewed by a Codex child: a new `delegate_task` for every round, with `role: "review"`, the default shared `isolation`, and `target` set to provider `codex`, the newest `gpt-*-sol` model that `orchestrator_capabilities` lists, and `options: {"reasoningEffort": "high"}`. Its `task` gives the worktree's absolute path, the branch, the accepted brief, and the instruction to read and follow `.claude/agents/reviewer.md` in that worktree. Wait for its report. If Codex or a Sol model is unavailable, say so and run the `reviewer` agent instead, with the same brief. Fix every blocking issue the review reports, then repeat from step 2. Stop after 3 review rounds.
4. Apply the [conditional backlog-review rule](../../AI.md); when triggered, propose changes and commit only approved edits.
5. Push the branch and open a pull request against `main`. The description states the accepted brief, the change, the test groups run and their results, the reviewer's final verdict and the model that gave it, any minor issues left, and any approved backlog edits made. If tests still fail or the last review is a FAIL, open it as a draft and start the description with what is unresolved. Leave the pull request open for the user unless they asked you to merge it.

## Standing criteria

The covering test groups pass and new behavior has tests in the right group; game behavior and rules are recorded in the matching `docs/` file; project terms from `CONTEXT.md` are used; the change stays within the brief, with no unrelated edits.
