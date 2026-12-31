-- Made-up data for practising. No real people.
insert into CustomersTbl (CusName, CusPhone, CusAddress, CusDob, CusJoinDate, CusGender, CusRating, Cusmail) values
    (N'Sample Customer One',   '0110000001', N'1 Example Road, Colombo', '1990-01-15', '2026-01-05', 'Female', 5, 'one@example.com'),
    (N'Sample Customer Two',   '0110000002', N'2 Example Road, Kandy',   '1985-06-20', '2026-02-10', 'Male',   4, 'two@example.com'),
    (N'Sample Customer Three', '0110000003', N'3 Example Road, Galle',   '1998-11-02', '2026-03-12', 'Female', 2, 'three@example.com');

insert into ProductTbl (ProName, ProductCode, ProSize, ProDescription) values
    (N'Dining table', 'P-001', 'Large',  N'Wooden, seats six'),
    (N'Office chair', 'P-002', 'Medium', N'Wheels and arm rests'),
    (N'Box of books', 'P-003', 'Small',  N'Sealed carton');

insert into VehicleTbl (VPlate, VType, VFuel, VSize, VYear, VAvailability) values
    ('DEMO-1001', 'Lorry',       'Diesel', 'Large',  2020, 'No'),
    ('DEMO-1002', 'Small Truck', 'Diesel', 'Medium', 2022, 'Yes'),
    ('DEMO-1003', 'Van',         'Petrol', 'Small',  2024, 'Yes');

insert into TransportTbl (CustName, Vehicle, Products, PickupDate, DeliveryDate, PickupLocation, Destination, Weight, Amount) values
    (N'Sample Customer One', 'DEMO-1001', N'Dining table', '2026-04-01', '2026-04-02', N'Colombo', N'Kandy', 80, 15000);
