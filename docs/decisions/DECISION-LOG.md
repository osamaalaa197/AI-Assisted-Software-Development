# Decision Log

| ID | Date | Phase | Decision | Rationale | Decided by |
|---|---|---|---|---|---|
| D-01 | 2026-12-11 | 00 | Six-phase gated lifecycle with one AI skill per phase | Matches assignment; gives review points to the BO | AI, pending BO ack |
| D-02 | 2026-12-11 | 00 | BO approval required at G1, G2, G3 and G6 | Business decisions belong to the BO | AI, pending BO ack |
| D-03 | 2026-12-11 | 01 | BO answered Q1–Q72 and gave clarifications C-01–C-11; they replace the AI's earlier proposed defaults | BO authority on business rules | BO |
| D-04 | 2026-12-11 | 01 | SRS rewritten as v1.0 (33 FR, 12 NFR) and submitted for Gate G1 | Align spec with BO answers | AI, pending G1 |
| D-05 | 2026-12-11 | 01 | Adopt explicit traceability chain BR→FR→FEAT→SCR/ADR→T→TC→BUG→release, with GitHub issues/milestones/labels | Manager guidance: process and the "why" of every decision are assessed, not only the product | Manager / AI |
| D-06 | 2026-12-11 | 01 | **Gate G1 passed:** SRS v1.0 approved by the BO, assumptions A-01–A-05 accepted | All requirements traced to BRD or BO answers | BO |
| D-07 | 2026-12-11 | 00 | Work continues in the BO's local clone; .gitattributes enforces LF line endings | Avoid Windows CRLF noise in diffs | AI |
| D-08 | 2026-12-11 | 02 | Design: Dashboard landing for both roles, map+list one result set, status shape+colour, inline proximity warning (DD-01…DD-07) | See ui-spec.md §9 for options and reasons | AI, pending G2 |
