# Code guide

How we write code here, and why. The weak examples are from the first version of this app. It worked, and it is a good place to learn from.

## The principles

| Principle | In plain words | Where to look |
|---|---|---|
| Single responsibility | A class has one reason to change | `Rules` decides, `TransportStore` saves, `RecordPage` shows |
| Don't repeat yourself | A fact lives in one place | `Roles`: menus and database ask the same table |
| Open for more, closed for change | Add without editing what works | A new role is one line in `Roles` and one word in `Schema.sql`. A new page is one `RecordSetup` |
| Dependencies are passed in | A class is given what it needs | `BoardWeek(plan, monday, today, ...)`: tests choose the day and the trips |
| Valid from the start | Wrong data cannot exist | `TransportOrder` refuses weight 0 while it is made |
| Fail loudly | Hide no bug | Only `UserError` becomes a message. Anything else may stop the app |
| Least privilege | People get what their work needs, no more | `Access.Require` at the top of every store method |
| Keep it simple | No layer without a job | The stores are static classes. Nothing here needs a second kind of store |

## Weak and better

### 1. Never build SQL from what people type

```csharp
// weak
string Query = "select count(*) from UsersTbl where UName='" + UNameTb.Text
             + "' and UPassword='" + PasswordTb.Text + "'";
```

```csharp
// better
Database.Query("select Id, Name, PasswordHash, Role from Users where Name = @name", ("@name", name));
```

Type `admin' --` as the name in the weak version, and the rest of the line becomes a comment. The password is never checked. With a parameter it is only a strange name. Try it by hand.

### 2. Never keep a password

The weak version saved passwords as they were typed, and the admin's password was `"password"`, written in the code. Anyone who copied the file had them all.

Now only a salted hash is kept, made with 100,000 rounds. It can check a password and cannot give it back. It is all in `PasswordHash`, and `Password_is_never_saved_as_typed` checks it.

### 3. Hiding a button is not a lock

```csharp
// better: the first line of every store method
Access.Require(user, Permission.ChangeTransports);
```

The menu hides pages to be polite. The store refuses, whoever calls it. The role is read from the database each time, so someone who lost it an hour ago is refused at once. `AccessTests` reads the first line of every store method, and tries the lock with every role.

### 4. Check and save in one step

```csharp
// weak: the list of free vehicles was read when the window opened, maybe an hour ago
cmd.ExecuteNonQuery();   // books
UpdateVehicle();         // then marks the vehicle as taken
```

Two desks can both see the vehicle as free before either books. Asking again just before is not enough either; it only makes the gap smaller. `Reserve` in `TransportStore` first writes to the vehicle's row, inside the transaction. The second desk has to wait there, and then sees the first booking. Only a real database can prove this, so no unit test covers it. The [test strategy](TEST-STRATEGY.md#check-by-hand) says how to check it by hand.

### 5. Ask for facts, not for flags

The weak version had a column "available: yes or no". Available *when*? After one trip in March the truck said "No" until somebody remembered to change it.

Now a vehicle is free if no job overlaps those days. Nothing has to be kept in step, so nothing can be forgotten.

### 6. One copy

```csharp
// weak: this line stood in eight windows
SqlConnection Con = new SqlConnection(@"Data Source=(LocalDB)\MSSQLLocalDB;AttachDbFilename=C:\Users\...");
```

It ran on one computer in the world. Now the address is in `App.config`, and only `Database` opens a connection. The list, the search and the form were copied from window to window too. `RecordPage` does them once, and `Pages` says what is different.

### 7. Many values belong together

A booking has nine values. Passed one by one, `From` and `To` are easy to swap, and every caller has to remember the rules. `TransportOrder` holds them, names them, and checks them.

### 8. Do not swallow errors

```csharp
// weak: every problem looks the same, and the connection stays open
catch (Exception Ex) { MessageBox.Show(Ex.Message); }
```

```csharp
// better: the two errors a person can solve become words, the rest stays loud
catch (SqlException error) when (Duplicate.Contains(error.Number))
{
    throw new UserError("That name, code or licence plate is already used.");
}
```

### 9. The clock is an input

`DateTime.Today` is read in one place, `App`, and passed on. In the tests today is always Thursday 13 May 2027. Without that, a board test passes on Tuesday and fails on Sunday. The one exception is the rule for a date of birth, which only asks if the day is before today.

### 10. Keep the rule apart from the question

This weak one is younger. It stood in `VehicleStore.Update` until the tests had to work without a database.

```csharp
// weak: to test the rule you need a database, a vehicle and a trip
var jobs = (int)Database.Value("select count(*) from Transports where ...");
if (vehicle.Condition == Vehicle.InRepair && jobs > 0)
    throw new UserError($"{vehicle.Plate} still has work ahead ({jobs}). ...");
```

```csharp
// better: the store asks for the fact, the rule decides
Rules.CheckRepair(vehicle, jobs);
```

Now one line tests the rule with 0 jobs and another with 1. `BoardWeek` is the same idea for the whole board: a plan goes in, and what to draw comes out.

It does not work everywhere. `Reserve` must check and save in one step (see 4), so that rule stays in SQL.

## Comments

The code says *what*. A comment says *why*, and only when the code cannot.

- At most **2 lines**, or **5** above a type
- At most **120 characters** a line, code too
- No `TODO`, and no code that is switched off. Git remembers it

```csharp
// weak: says what everyone can read
// opens the connection
connection.Open();
```

```csharp
// better: says what you would not guess
// DayOfWeek starts on Sunday, so Sunday (0) belongs to the Monday six days before it.
```

`CodeRules` checks this in every build, so nobody has to argue about it in a review.

## Before a pull request

1. `dotnet format --verify-no-changes`
2. `dotnet test`
3. Read your own change once, as if someone else wrote it. Can a line go? Does each name say what it is?
4. A new rule needs a test at its edge, and a risk from the [test strategy](TEST-STRATEGY.md)
