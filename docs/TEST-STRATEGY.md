# Test strategy

Testing starts with a question: what could go wrong here that would really hurt this company? Each answer is a
risk with a number. Every test says which risk it guards. A test compares this page with the code, so the table
cannot promise a test that is not there.

This repo has **unit tests only**. They call the rules directly: no window opens, no program starts, no database is
needed. That makes them fast and easy to run anywhere. It also means that some things are checked by hand. They
are written down below, in the open.

## The risks

| Risk | What could go wrong | What it would cost | Where it is tested |
|---|---|---|---|
| R1 | Someone sees or changes what their role does not allow, or signs in as somebody else | Private data and money figures leak | `AccessTests`, `SignInTests`, `RecordPageTests`, `BusinessRuleTests` |
| R2 | One vehicle gets two jobs on the same day, or a job while it is in repair | A customer waits for a truck that never comes | `BoardWeekTests`, `PagesTests`, `BusinessRuleTests` |
| R3 | An impossible order is saved: too big for the vehicle, no weight, delivered before pickup | The driver finds out at the door | `BusinessRuleTests` |
| R4 | A record is saved with wrong or missing details | Nobody can call the customer back | `BusinessRuleTests`, `RecordPageTests`, `PagesTests` |
| R5 | A total is wrong, or the report is missing | Wrong decisions, wrong books | `IncomeTests` |
| R6 | People cannot read, reach or use something on the screen, or the program does not run | The work goes back to paper | `ThemeTests`, `RecordPageTests`, `PagesTests` |
| R7 | Work is overwritten, deleted or thrown away by accident | Somebody types it all again, or it is gone | `RecordPageTests` |
| R8 | The board says something that is not true | The dispatcher plans on it | `BoardWeekTests`, `PagesTests` |

A risk with a test is not a risk that is gone. Read the part about what is not tested as well.

## What each group of tests looks at

| Tests | What they are good for |
|---|---|
| `BusinessRuleTests` | The limits: 0 and 1, the shortest phone number, delivery on the same day |
| `AccessTests`, `SignInTests` | The lock for roles, the menu of each role, passwords |
| `BoardWeekTests` | What the board says about a week, for a plan made in memory |
| `RecordPageTests`, `PagesTests` | What a form asks, refuses and keeps, and if its words match the database |
| `IncomeTests` | Empty months and the length of the bars |
| `ThemeTests` | The contrast of the colours, worked out from `Theme.xaml` |
| `RepoRulesTests` | The repo itself: comments, line length, this page, and that no test needs more than the code |

## Techniques used, with an example of each

- **Boundary values.** A trip lasts from day 30 to day 32. The interesting days are 29, 30, 32 and 33.
  See `Vehicle_is_busy_from_the_first_to_the_last_day`.
- **Decision table.** Four roles times every store method, written out in `AccessTests`. A new method that is not in
  the table, or does not ask for permission in its first line, fails the build.
- **State change.** A form that asks "really delete?", takes no for an answer, and asks again. See `Delete_asks_first`.
- **Comparing two sources.** The words a form offers must be the words `Schema.sql` accepts.
  See `Every_choice_is_a_word_the_database_accepts`.
- **Error guessing.** A search for `50% [new] 'x'`, an income above two billion, a weight of "heavy".

## How the tests stay honest

- "Today" is always Thursday 13 May 2027 in the tests, so nothing breaks at midnight or in February. The only
  exception is the date of birth, which is compared with the real today.
- Expected values are written out by hand. A test that asks the app what the app should say proves nothing.
- The saved password in `SignInTests` was made with another program. If somebody weakens the hashing, it no longer fits.
- The page tests use the app's own pages. Only the calls to the database are replaced, by a table in memory.

## What is not tested

No automatic test guards these. After a change nearby, check them by hand.

- **R2: the lock against double booking.** It is SQL in `TransportStore.Reserve`, and so is the list of free
  vehicles. Two desks that book at the same moment are safe only because the database makes one of them wait. A
  unit test cannot show that. The board's own rule for a busy day is tested, but the board is not the lock.
- **R1: the way to the lock.** `AccessTests` reads the first line of each store method and tries the lock with every
  role. It does not run the store. That the role is read again from the database each time, and that the user name
  goes in as a parameter, can be seen in the code and is not tested.
- **R3, R4, R7: what the database does.** Saving and reading back, refusing a name twice, refusing to delete a
  customer who still has a transport.
- **R5: the adding up and the report.** The totals and the best customers are worked out in SQL. The PDF is never made.
- **R6: every window.** Cut text, the smallest window, the keyboard, names for screen readers, the edge of an input,
  and if the program starts at all.
- **R8: the drawing.** The tests know which trips are on the road, not that the sign is orange. Which trips belong
  to a week is asked in SQL.
- Windows display settings of 125% and more, and many people at once.
- The database without the app. Roles are checked in the app's own code, so another program with access to the
  database goes around them. A small server between the two would close that.

## Check by hand

Ten minutes, before a change to a store, a window or the database is merged. Start with
`dotnet run --project Haulday -- --reset-database`. It throws away your own practice data.

1. Sign in as `dispatcher` with a wrong password, then with the right one. Try the name `dispatcher' --` too.
2. On the board, count the orange signs and compare with the line under the date.
3. Book a free vehicle. Close the app, start it again, and look if the trip is still there.
4. Start the app twice, the second time with `dotnet run --project Haulday --no-build`. In both, open a new transport for
   the same vehicle and the same day, then save both. The second one must say that the vehicle already has a job.
5. Try to put a vehicle with work ahead into repair, and to delete a customer who has a transport. Both must be refused.
6. Sign in as `accountant`. Compare the total with the prices on **Transports**, then save the PDF and open it.
7. Open every page in the smallest window. Is any text cut? Can you reach everything with the Tab key?

## When a change may go in

`dotnet format --verify-no-changes` and `dotnet test` are green, and the steps above were done if the change touches a
store, a window or the database.
