create table CustomersTbl (
    Cusid       int identity primary key,
    CusName     nvarchar(100) not null,
    CusPhone    nvarchar(20)  not null,
    CusAddress  nvarchar(200) not null,
    CusDob      date          not null,
    CusJoinDate date          not null,
    CusGender   nvarchar(10)  not null,
    CusRating   int           not null check (CusRating between 1 and 5),
    Cusmail     nvarchar(100) not null
);

create table ProductTbl (
    Proid          int identity primary key,
    ProName        nvarchar(100) not null unique,
    ProductCode    nvarchar(20)  not null unique,
    ProSize        nvarchar(10)  not null,
    ProDescription nvarchar(200) not null
);

create table VehicleTbl (
    VPlate        nvarchar(20) primary key,
    VType         nvarchar(20) not null,
    VFuel         nvarchar(10) not null,
    VSize         nvarchar(10) not null,
    VYear         int          not null,
    VAvailability nvarchar(3)  not null check (VAvailability in ('Yes', 'No'))
);

create table UsersTbl (
    UId       int identity primary key,
    UName     nvarchar(50)  not null unique,
    UPhone    nvarchar(20)  not null,
    UPassword nvarchar(200) not null, -- a salted hash, never the password itself
    UJoinDate date          not null,
    UIsAdmin  bit           not null default 0
);

create table TransportTbl (
    Transportid    int identity primary key,
    CustName       nvarchar(100) not null,
    Vehicle        nvarchar(20)  not null references VehicleTbl (VPlate),
    Products       nvarchar(100) not null,
    PickupDate     date          not null,
    DeliveryDate   date          not null,
    PickupLocation nvarchar(100) not null,
    Destination    nvarchar(100) not null,
    Weight         int           not null check (Weight > 0),
    Amount         int           not null check (Amount > 0),
    check (DeliveryDate >= PickupDate)
);
