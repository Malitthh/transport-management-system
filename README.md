<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/brand/logo-light.svg">
  <img src="docs/brand/logo-dark.svg" alt="Haulday" width="220">
</picture>

A Windows app for a small transport company. It answers one question all day long: **which truck goes where, and when?**

Two people can book the same truck for the same morning on paper. Then a customer stands next to a packed wardrobe and nobody comes. Haulday makes that impossible: a vehicle has one job a day, whoever books it and however fast.

![The board: every vehicle, every day of the week, and what is on the road now](docs/screens/board.png)

## What it does

- **Board.** The week at a glance. Orange is on the road, blue is planned, grey is done, stripes are in repair. Click a free vehicle to book it, click a trip to change it.
- **Transports.** Pick the days first, and only vehicles that are free on those days are offered.
- **Customers, vehicles, products.** Search, add, change and delete, with messages that say what to do.
- **Income.** Totals by month and by customer, and a report as PDF.
- **Four roles.** Each person sees and changes only what their work needs.

| | |
|---|---|
| ![Transports](docs/screens/transports.png) | ![Vehicles](docs/screens/vehicles.png) |
| ![Income](docs/screens/income.png) | ![Sign in](docs/screens/sign-in.jpg) |

All names, phone numbers and prices are made up.

## What you need

- Windows 10 or 11
- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). Check it with `dotnet --version`
- [SQL Server Express LocalDB](https://learn.microsoft.com/sql/database-engine/configure-windows/sql-server-express-localdb), to run the app. The tests do not need it. Check it with `sqllocaldb info`. Visual Studio brings it along with the "Data storage and processing" workload
- [Git](https://git-scm.com/downloads)

## Quick start

```powershell
git clone https://github.com/Malitthh/transport-management-system.git
cd transport-management-system
dotnet run --project Haulday
```

The first start creates the database and fills it with a week of work, so the board is never empty. Sign in with one of these:

| User name | Password | May see | May change |
|---|---|---|---|
| `admin` | `admin123` | Everything | Everything |
| `dispatcher` | `dispatcher123` | The daily work | Transports, vehicles, products |
| `frontdesk` | `frontdesk123` | The daily work | Customers |
| `accountant` | `accountant123` | The daily work and income | Nothing |

These logins are for practising. Before real customers go in:

- Sign in as admin and change all four passwords. Everybody can read them here.
- Know where the lock is. Haulday checks the role before every read and every change, but the app talks to the database directly. Somebody who may open the database with another program sees everything. On a shared SQL Server, give that access only to people you would make an admin.

Haulday sends nothing over the internet and writes no log. The data stays in your database.

To throw everything away and start again:

```powershell
dotnet run --project Haulday -- --reset-database
```

## Use it by hand first

Take fifteen minutes before you read any code. You cannot test what you do not know.

1. Sign in as `dispatcher`. How many vehicles are on the road? Count the orange signs and compare with the line under the date.
2. Click **Book** beside a free vehicle and fill in the form. Watch the new sign appear.
3. Book the same vehicle for the same day again. Is it still offered?
4. Try to send the wardrobe in a van. Read the message. Does it tell you what is wrong?
5. Give a transport a delivery day before its pickup day.
6. On **Vehicles**, put a truck that has work ahead into repair. What should happen? Decide first, then try.
7. Sign out and sign in as `frontdesk`. What is missing, and is that right for this person?

For each step ask: *would this help or hurt the people at work?* That question is the job. The code only asks it faster.

## Run the tests

```powershell
dotnet test
```

You should see **167 tests pass**. They are unit tests: they call the rules directly, open no window and need no database. So you can go on working meanwhile, and your data is never touched.

```powershell
# one risk, for example double bookings
dotnet test --filter "Risk=R2"

# only the rules for the repo itself: comments, line length, the strategy page
dotnet test --filter "Category=Rules"

# before a pull request
dotnet format --verify-no-changes
dotnet test
```

Unit tests cannot see a window or a real database. What that leaves open, and how to check it by hand in ten minutes, is in the [test strategy](docs/TEST-STRATEGY.md#what-is-not-tested).

## How it is laid out

```
Haulday/Models/       the business: roles, rules, orders. No window, no SQL
Haulday/Data/         the database: one store per table, the lock for roles, the password hash
Haulday/Reports/      the PDF
Haulday/Ui/Models/    what a page knows and can do. No window, so it is easy to follow
Haulday/Ui/           how it looks
Tests/                unit tests: the rules, the roles, the board, the forms
Tests/Support/        sample data in memory, and the writing rules
docs/                 test strategy, code guide, design guide
```

A booking travels from the top to the bottom: the page collects it, `TransportOrder` refuses impossible values, `TransportStore` checks the role and reserves the vehicle, and the database has the last word.

## Write your first test

Question: *someone types a phone number with spaces, the way it is printed on a card. What does the app say?* Put this inside the class in `Tests/BusinessRuleTests.cs`:

```csharp
[Fact]
[Trait("Risk", "R4")]
public void Phone_number_with_spaces_is_explained()
{
    var error = Assert.Throws<UserError>(() => NewCustomer(phone: "0491 570 006"));

    Assert.Equal("The phone number must have 9 to 15 digits", error.Message);
}
```

Run it alone:

```powershell
dotnet test --filter "FullyQualifiedName~Phone_number_with_spaces_is_explained"
```

Then **make it fail on purpose**: take the spaces out of the number and run it again. A test you have never seen fail may be checking nothing.

Now read the message once more, as the person at the desk. They typed ten digits, and the app asks for 9 to 15. The test is green and the message is still no help. Seeing that is your job, not the test's. How would you change the rule?

## Practise, from easy to hard

These are real gaps in the app, not invented ones. Put each new rule in `Haulday/Models`, where a unit test can reach it without a database. What needs a window or two desks, check by hand.

| Task | It is good when |
|---|---|
| 1. Income counts planned trips as if they were paid already. Show both amounts | A trip that ends today is on the right side, and a test says which side that is |
| 2. Stop someone from deleting a transport that is on the road | The message says why, and a test covers a trip that ended yesterday, ends today and starts tomorrow |
| 3. Give each vehicle a limit in kilograms. Today only the size is compared | One rule, one new column, and tests at the limit and one above it |
| 4. Lock an account after five wrong passwords | A test proves that the right password is refused too, and an admin can open it again |
| 5. Two people change the same transport. The last one wins and nobody notices | The second person is told, and nothing they typed is lost. Try it with two windows |
| 6. Write down who booked and changed what | The accountant can read it, and nobody can change it |

## Read next

- [Test strategy](docs/TEST-STRATEGY.md): the risks, the techniques, and what we leave out
- [Code guide](docs/CODE-GUIDE.md): the principles, with weak and better code side by side
- [Design guide](docs/DESIGN.md): why the board looks like road signs, and what each colour means

## Problems

| What you see | What to do |
|---|---|
| "Haulday cannot reach SQL Server LocalDB" | Run `sqllocaldb start MSSQLLocalDB`. If Windows does not know the command, install LocalDB from the link above |
| `An Application Control policy has blocked this file` | Windows Smart App Control blocks programs that were just built. Fork the repo and run the tests in the Actions tab |
| You want another SQL Server | Set `HAULDAY_DATABASE` to its connection string, or change the line in `Haulday/App.config` |

## Contributing

Fork the repo, make a branch, add a test, run the two commands under "before a pull request", and open a pull request. For questions, [open an issue](https://github.com/Malitthh/transport-management-system/issues).

The photos are from Unsplash; [names and links](Haulday/Ui/Photos/LICENCE.txt). The font is made from Overpass; [licence](Haulday/Ui/Fonts/LICENCE.txt).
