-- Made-up data for practising. No real people; the phone numbers are reserved for films and books. The days are counted from @monday, so the board is never empty.
insert into Customers (Name, Phone, Address, Born, Joined, Gender, Rating, Email) values
    (N'Olivia Bennett', '0491570006', N'1 Example Street, Newcastle NSW', '1990-01-15', '2026-01-05', 'Female', 5, 'olivia@example.com'),
    (N'Jack Turner',    '0491570156', N'2 Example Street, Melbourne VIC', '1985-06-20', '2026-02-10', 'Male',   4, 'jack@example.com'),
    (N'Emma Clarke',    '0491570157', N'3 Example Street, Brisbane QLD',  '1998-11-02', '2026-03-12', 'Female', 2, 'emma@example.com'),
    (N'Noah Hughes',    '0491570158', N'4 Example Street, Cairns QLD',    '1979-04-09', '2026-03-30', 'Male',   3, 'noah@example.com'),
    (N'Grace Mitchell', '0491570159', N'5 Example Street, Perth WA',      '1994-08-23', '2026-05-18', 'Female', 5, 'grace@example.com'),
    (N'Liam Walker',    '0491570110', N'6 Example Street, Geelong VIC',   '1988-12-01', '2026-06-02', 'Male',   4, 'liam@example.com');

insert into Products (Name, Code, Size, Description) values
    (N'Dining table',     'P-001', 'Large',  N'Wooden, seats six'),
    (N'Wardrobe',         'P-002', 'Large',  N'Two doors, taken apart'),
    (N'Office chairs',    'P-003', 'Medium', N'Set of four, with wheels'),
    (N'Fridge',           'P-004', 'Medium', N'Keep upright'),
    (N'Boxes of books',   'P-005', 'Small',  N'Sealed cartons'),
    (N'Boxes of clothes', 'P-006', 'Small',  N'Sealed cartons');

insert into Vehicles (Plate, Type, Fuel, Size, Year, Condition, Photo) values
    ('HD-101', 'Semi-trailer', 'Diesel',   'Large',  2020, 'Ready', 'White semi-trailer'),
    ('HD-102', 'Semi-trailer', 'Diesel',   'Large',  2023, 'Ready', 'Red semi-trailer'),
    ('HD-201', 'Box truck',    'Diesel',   'Medium', 2022, 'Ready', 'Box truck with a red cab'),
    ('HD-202', 'Box truck',    'Diesel',   'Medium', 2017, 'In repair', 'White box truck'),
    ('HD-301', 'Van',          'Electric', 'Small',  2024, 'Ready', 'White van with windows'),
    ('HD-302', 'Van',          'Petrol',   'Small',  2021, 'Ready', 'White van');

insert into Transports (CustomerId, ProductId, Vehicle, Pickup, Delivery, FromPlace, ToPlace, Weight, Amount)
select CustomerId, ProductId, Vehicle, dateadd(day, FirstDay, @monday), dateadd(day, LastDay, @monday),
       FromPlace, ToPlace, Weight, Amount
from (values
    (5, 5, 'HD-301', -96, -96, N'Perth',     N'Fremantle',   40,    95),
    (1, 1, 'HD-101', -88, -87, N'Newcastle', N'Sydney',      90,   480),
    (2, 4, 'HD-201', -61, -60, N'Melbourne', N'Ballarat',    70,   390),
    (6, 3, 'HD-202', -55, -54, N'Geelong',   N'Bendigo',     60,   360),
    (1, 2, 'HD-102', -33, -31, N'Sydney',    N'Brisbane',   110,  1450),
    (5, 6, 'HD-302', -27, -27, N'Perth',     N'Mandurah',    25,   120),
    (2, 1, 'HD-101',  -6,  -4, N'Melbourne', N'Sydney',      85,  1280),
    (1, 2, 'HD-101',   0,   1, N'Sydney',    N'Newcastle',  110,   520),
    (3, 2, 'HD-102',   1,   4, N'Brisbane',  N'Cairns',     120,  2350),
    (6, 4, 'HD-201',   2,   2, N'Geelong',   N'Melbourne',   70,   240),
    (2, 1, 'HD-101',   3,   4, N'Newcastle', N'Sydney',      85,   540),
    (5, 5, 'HD-301',   3,   3, N'Perth',     N'Fremantle',   40,    95),
    (6, 3, 'HD-201',   4,   5, N'Melbourne', N'Adelaide',    60,   890),
    (5, 6, 'HD-301',   5,   6, N'Perth',     N'Bunbury',     30,   310),
    (4, 1, 'HD-102',   6,   6, N'Cairns',    N'Townsville',  90,   620),
    (5, 5, 'HD-302',   8,   8, N'Perth',     N'Joondalup',   35,    85)
) as Job (CustomerId, ProductId, Vehicle, FirstDay, LastDay, FromPlace, ToPlace, Weight, Amount);
