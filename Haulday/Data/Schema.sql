create table Customers (
    Id      int identity primary key,
    Name    nvarchar(100) not null,
    Phone   nvarchar(20)  not null,
    Address nvarchar(200) not null,
    Born    date          not null,
    Joined  date          not null,
    Gender  nvarchar(10)  not null,
    Rating  int           not null check (Rating between 1 and 5),
    Email   nvarchar(100) not null
);

create table Products (
    Id          int identity primary key,
    Name        nvarchar(100) not null unique,
    Code        nvarchar(20)  not null unique,
    Size        nvarchar(10)  not null check (Size in ('Small', 'Medium', 'Large')),
    Description nvarchar(200) not null
);

create table Vehicles (
    Plate     nvarchar(20) primary key,
    Type      nvarchar(20) not null check (Type in ('Van', 'Box truck', 'Semi-trailer')),
    Fuel      nvarchar(10) not null,
    Size      nvarchar(10) not null check (Size in ('Small', 'Medium', 'Large')),
    Year      int          not null,
    Condition nvarchar(10) not null check (Condition in ('Ready', 'In repair')),
    Photo     nvarchar(50) not null -- a file name in Ui/Photos, without .jpg
);

create table Users (
    Id           int identity primary key,
    Name         nvarchar(50)  not null unique,
    Phone        nvarchar(20)  not null,
    PasswordHash nvarchar(200) not null, -- salted, never the password itself
    Joined       date          not null,
    Role         nvarchar(20)  not null check (Role in ('Admin', 'Dispatcher', 'FrontDesk', 'Accountant'))
);

create table Transports (
    Id          int identity primary key,
    CustomerId  int           not null references Customers (Id),
    ProductId   int           not null references Products (Id),
    Vehicle     nvarchar(20)  not null references Vehicles (Plate),
    Pickup      date          not null,
    Delivery    date          not null,
    FromPlace   nvarchar(100) not null,
    ToPlace     nvarchar(100) not null,
    Weight      int           not null check (Weight > 0),
    Amount      int           not null check (Amount > 0),
    check (Delivery >= Pickup)
);
