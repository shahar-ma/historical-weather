# AI Notes

## Tools used

I used Muse, Meta's AI assistant, in a chat session throughout the
exercise: for the initial project and commit plan, design reviews of each
component before writing it, draft code and tests that I then applied,
built, and committed myself, and diagnosis when behavior surprised me. I
scaffolded the repository and projects myself locally, and I had written
an earlier first draft of the whole solution before the planning session,
which turned out to match the planned structure closely.

## Prompts that helped

Representative prompts and questions from the session:

- "Map out the project structure and commit plan." This produced the
  layout, the small-commit sequence, and the design decisions I could
  then accept, reject, or refine one at a time instead of receiving one
  large code dump.
- "Shouldn't the date parser be an extension class?" Working through why
  the answer is no, parsing here is a policy with fixed formats and
  invalid reasons rather than an intrinsic string operation, led to the
  static `DateParser` design and a cleaner walkthrough explanation.
- "How would you implement the test file?" for the Open-Meteo client. The
  resulting stub-handler tests asserted the actual request URI, query
  parameters, units, and timezone, and included a cancellation test that
  immediately caught a real bug, described below.
- Pasting raw evidence back into the chat, such as `git status` output,
  analyzer messages, and the live endpoint JSON, and asking for a
  diagnosis. Several catches came from the assistant reading that
  evidence literally, including a test file that did not belong in the
  commit being prepared and a frontend/backend port mismatch.

## Where the AI was wrong or not ideal

Three concrete examples, all caught by building, testing, or running the
code rather than by trusting the output:

1. The assistant initially suggested leaving XML documentation generation
   off to keep the exercise small. That conflicted with my goal of
   showing professional code rather than a proof of concept. I corrected
   the bar, and the project now documents public types with
   documentation warnings promoted to build errors.
2. The initial project plan omitted how to generate the React client. I
   caught the gap, which led to explicit Vite template generation and
   cleanup steps. Hand-writing the client configuration in my first
   draft had already produced a missing `tsconfig.json` and a failing
   frontend build, so generating from the template mattered.
3. A registration snippet from the assistant referenced a
   `CacheFolder` option that does not exist; the actual property is
   `CacheFolderPath`. The compiler flagged it and I reported the exact
   mismatch back. It is a small example of why every AI-provided snippet
   in this repo was compiled and tested before committing.

A related catch was mine rather than the assistant's: the shipped
`dates.txt` initially contained only the invalid April 31 line. The unit
test suite was green because tests write their own temporary input files,
and only the live endpoint smoke test exposed the incomplete input. That
is recorded here because it shaped how I verified the rest of the work:
green tests plus a real end-to-end call, not either one alone.

The cancellation test is worth mentioning as the opposite case, where a
test written with AI assistance caught a bug in code also drafted with AI
assistance: the first client draft caught `TaskCanceledException` and
swallowed caller cancellation, so the test failed with "no exception was
thrown." The fix was a cleaner contract, a typed fetch result plus a
dedicated exception for upstream status failures, with cancellation
propagating untouched.

## What I wrote or decided myself

- The repository name, `historical-weather`, removing Dallas because the
  location is configuration while Dallas, TX remains the required
  default.
- The stack: ASP.NET Core on .NET 10 with React, TypeScript, and Vite,
  matching my production experience.
- The professional-code standard: XML documentation with build
  enforcement, one public type per file, no template residue, and
  analyzer warnings treated as work to fix, including source-generated
  logger messages for the expensive-logging-argument warning, consistent
  with my other repositories.
- The static `DateParser` shape, the folder split between boundary
  models and internal service types, and splitting unrelated changes
  into their own commits so the history tells the true story.
- Catching the missing controller unit test. The assistant had argued
  the thin controller needed none; the ProblemDetails mapping is
  controller-only behavior, so it got tests.
- Final verification: builds, the full test suite, live endpoint calls
  before and after the cache warmed, and running the client against the
  real backend.
