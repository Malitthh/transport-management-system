# Test strategy

Testing starts with a question: what could go wrong here that would really hurt this company? Each answer is a
risk with a number. Every test says which risk it guards, and a test checks that no risk is without a test.

## The risks

| Risk | What could go wrong | What it would cost | Where it is tested |
|---|---|---|---|
| R1 | Someone sees or changes what their role does not allow, or signs in as somebody else | Private data and money figures leak | `RoleTests`, `DataTests`, `WindowTests` |
| R2 | One vehicle gets two jobs on the same day, or a job while it is in repair | A customer waits for a truck that never comes | `DataTests`, `BoardTests` |
| R3 | An impossible order is saved: too big for the vehicle, no weight, delivered before pickup | The driver finds out at the door | `BusinessRuleTests`, `DataTests` |
| R4 | A record is saved with wrong or missing details | Nobody can call the customer back | `BusinessRuleTests`, `WindowTests` |
| R5 | A total is wrong, or the report is missing | Wrong decisions, wrong books | `DataTests`, `WindowTests` |
| R6 | People cannot read, reach or use something on the screen, or the program does not run | The work goes back to paper | `WindowTests`, `BoardTests`, `ProgramTests` |
| R7 | Work is overwritten, deleted or thrown away by accident | Somebody types it all again, or it is gone | `DataTests`, `WindowTests`, `BoardTests` |
| R8 | The board says something that is not true | The dispatcher plans on it | `BoardTests` |

## Why the tests are where they are

A test should be as low as possible and as high as needed.

| Level | What it is good for here | Speed |
|---|---|---|
| Rules (`BusinessRuleTests`) | Limits: 0 and 1, the shortest phone number, delivery on the same day | All in a moment |
| Database (`DataTests`, `RoleTests`) | What only a real database can show: overlaps, two desks at once, roles, totals | Under a second each |
| Screens (`WindowTests`, `BoardTests`) | What a person meets: messages, empty forms, cut text, contrast | About a second each |
| Program (`ProgramTests`) | One journey through the real `Haulday.exe`, from outside | A few seconds, so there is only one |

## Techniques used, with an example of each

- **Boundary values.** A trip lasts from day 30 to day 32. The interesting bookings end on 29 and 30 and start on
  32 and 33. See `Vehicle_has_one_job_a_day`.
- **Decision table.** Four roles times every method that touches data, written out in `RoleTests`. A new method that
  is not in the table fails the build.
- **Race.** Two threads wait for each other and book the same vehicle at the same moment, ten times.
  See `Two_desks_cannot_book_one_vehicle_at_the_same_moment`.
- **State change.** Someone loses a role while they are still signed in.
- **Error guessing.** SQL in the user name, a search for `50% [new] 'x'`, a total above two billion.

## How the tests stay honest

- Every test starts with a new database called `HauldayTests`. The app's own data is never touched.
- "Today" is always Thursday 13 May 2027 in the tests, so nothing breaks at midnight or in February.
- A button that is covered by something else cannot be clicked in a test either.
- Expected values are written out by hand. A test that asks the app what the app should say proves nothing.

## What is not tested

- How the report looks. The test only knows it is a PDF; open `transport-report.pdf` from the test results and look.
- Windows display settings of 125% and more. WPF scales by itself, but nobody has checked every page.
- The database without the app. Roles are checked in the app's own code, so another program with access to the
  database goes around them. A small server between the two would close that.
- Many people at once. Two desks are tested, a hundred are not.
