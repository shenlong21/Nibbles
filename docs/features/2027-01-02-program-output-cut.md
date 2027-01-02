# A program's output is cut short on a busy machine, and taken as whole

status: approved
path: full
branch: fix/program-output-cut

## Asks

The owner's words, as said, dated. Only ever added to.

- A1 (2027-01-02) "lets make a release", then the log of the Windows run, with no words of their own: `StagedTextTests.TheStagedLinesAreFoundFromTheDiff` failed with "Git names a repository elsewhere than the one found in ..., so Nibbles does not work on it."

## Requirement

Approved by the owner: 2027-01-02 ("Approve R1 and R2")

It is not small: it is in how programs are started (`README.md`, The small path).

- [ ] R1 What a program wrote before it ended is read whole, however busy Nibbles' own threads are (A1)
  Held by a test that fails without the mending
- [ ] R2 A program that has ended is still given after about 2 seconds where something it left behind holds its output open, as now (A1)
  Such as a browser that Git's sign-in opened

## What was found

- `ChildProcesses.RunAsync` waits 2 seconds for the output once the program has ended, then goes on with what it has. It cannot tell
  output held open by something left behind from output Nibbles has not got round to reading, and says nothing of either.
- Made to happen on Windows, with real Git in a good repository, six loops for 45 s, the pool's threads kept busy: with 100 pieces of
  work of 1 s waiting, 13 of 687 runs ended with 0 and gave no text. With 20 of 0.3 s, 0 of 1425; with none, 0 of 1865.
- No text makes `Git.OpenAsync` say the words of A1. That it was this in CI's run is not seen, but the words are the same, and the run
  was at its busiest, 7 s after its start.
- Released since 0.1.5 (`84a4ee1`). All that reads a program to its end goes through it: Git's commands, a clone and the looking for
  language servers. With Git's answer gone, a list of changes could be shown empty.

## Questions

None.

## Design

(architect)

## Plan

(after the design)

## Crash check

(before the review)

## Review

## Audit
