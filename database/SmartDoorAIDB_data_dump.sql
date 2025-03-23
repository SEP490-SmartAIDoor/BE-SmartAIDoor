-- MySQL dump 10.13  Distrib 8.0.38, for Win64 (x86_64)
--
-- Host: 127.0.0.1    Database: smartdooraidb
-- ------------------------------------------------------
-- Server version	8.0.39

/*!40101 SET @OLD_CHARACTER_SET_CLIENT=@@CHARACTER_SET_CLIENT */;
/*!40101 SET @OLD_CHARACTER_SET_RESULTS=@@CHARACTER_SET_RESULTS */;
/*!40101 SET @OLD_COLLATION_CONNECTION=@@COLLATION_CONNECTION */;
/*!50503 SET NAMES utf8 */;
/*!40103 SET @OLD_TIME_ZONE=@@TIME_ZONE */;
/*!40103 SET TIME_ZONE='+00:00' */;
/*!40014 SET @OLD_UNIQUE_CHECKS=@@UNIQUE_CHECKS, UNIQUE_CHECKS=0 */;
/*!40014 SET @OLD_FOREIGN_KEY_CHECKS=@@FOREIGN_KEY_CHECKS, FOREIGN_KEY_CHECKS=0 */;
/*!40101 SET @OLD_SQL_MODE=@@SQL_MODE, SQL_MODE='NO_AUTO_VALUE_ON_ZERO' */;
/*!40111 SET @OLD_SQL_NOTES=@@SQL_NOTES, SQL_NOTES=0 */;

--
-- Dumping data for table `__efmigrationshistory`
--

/*!40000 ALTER TABLE `__efmigrationshistory` DISABLE KEYS */;
INSERT INTO `__efmigrationshistory` (`MigrationId`, `ProductVersion`) VALUES ('20250323063727_Initial','8.0.2');
/*!40000 ALTER TABLE `__efmigrationshistory` ENABLE KEYS */;

--
-- Dumping data for table `accesslogs`
--

/*!40000 ALTER TABLE `accesslogs` DISABLE KEYS */;
/*!40000 ALTER TABLE `accesslogs` ENABLE KEYS */;

--
-- Dumping data for table `companies`
--

/*!40000 ALTER TABLE `companies` DISABLE KEYS */;
INSERT INTO `companies` (`Id`, `OrganizationID`, `CompanyTypeID`, `CompanyName`, `EmployeeCount`, `Code`, `CreatedBy`, `CreatedDate`, `StartDate`, `EndDate`, `LastUpdatedBy`, `LastUpdatedDate`, `IsDeleted`) VALUES ('08dd69dc-0f21-426b-81dc-1d9a84f34f51','f6189264-01b4-4b7f-80dd-aec23282f753','08dd69db-a589-43a3-86fa-8ff2a1779d44','FPT Company',0,'COMPANY-250323-000001','customer2','2025-03-23 07:26:42.392503',NULL,NULL,'customer2','2025-03-23 07:26:42.392504',0),('08dd69dc-1f4f-4876-84ea-b5252efa80fb','f6189264-01b4-4b7f-80dd-aec23282f759','08dd69db-a589-43a3-86fa-8ff2a1779d44','Nividia Company',0,'COMPANY-250323-000002','customer2','2025-03-23 07:27:09.548642',NULL,NULL,'customer2','2025-03-23 07:27:09.548642',0);
/*!40000 ALTER TABLE `companies` ENABLE KEYS */;

--
-- Dumping data for table `companymodels`
--

/*!40000 ALTER TABLE `companymodels` DISABLE KEYS */;
/*!40000 ALTER TABLE `companymodels` ENABLE KEYS */;

--
-- Dumping data for table `companytypes`
--

/*!40000 ALTER TABLE `companytypes` DISABLE KEYS */;
INSERT INTO `companytypes` (`Id`, `TypeName`, `Code`, `CreatedBy`, `CreatedDate`, `StartDate`, `EndDate`, `LastUpdatedBy`, `LastUpdatedDate`, `IsDeleted`) VALUES ('08dd69db-a589-43a3-86fa-8ff2a1779d44','SMALL','COMPANYTYPE-250323-000005',NULL,'2025-03-23 14:23:45.242783',NULL,NULL,NULL,NULL,0);
/*!40000 ALTER TABLE `companytypes` ENABLE KEYS */;

--
-- Dumping data for table `devices`
--

/*!40000 ALTER TABLE `devices` DISABLE KEYS */;
INSERT INTO `devices` (`Id`, `UserID`, `CompanyID`, `DeviceName`, `SerialNumber`, `ManufactureDate`, `Manufacturer`, `Status`, `Model`, `TotalQuantity`, `Code`, `CreatedBy`, `CreatedDate`, `StartDate`, `EndDate`, `LastUpdatedBy`, `LastUpdatedDate`, `IsDeleted`) VALUES ('08dd69db-59c6-43e3-8b6c-923547176b57','08dd69da-9743-4fb2-861e-f8156db071d8',NULL,'DEVICE-001','DV001','2025-03-13 00:00:00.000000','VIENMINH','AVAILABLE','Version 1',10,'DEVICE-250323-000001','ADMIN','2025-03-23 14:21:38.131094',NULL,NULL,NULL,NULL,0),('08dd69db-619e-41e4-87b7-4f75234811d1','08dd69da-9743-4fb2-861e-f8156db071d8',NULL,'DEVICE-002','DV002','2025-03-13 00:00:00.000000','VIENMINH','AVAILABLE','Version 2',20,'DEVICE-250323-000002','ADMIN','2025-03-23 14:21:51.297318',NULL,NULL,NULL,NULL,0),('08dd69db-6b4a-4aba-8794-0eb0cf38b0cd','08dd69da-9743-4fb2-861e-f8156db071d8',NULL,'DEVICE-003','DV003','2025-03-08 00:00:00.000000','VIENMINH','AVAILABLE','Version 3',20,'DEVICE-250323-000003','ADMIN','2025-03-23 14:22:07.527238',NULL,NULL,'ADMIN','2025-03-23 14:31:24.732024',0),('08dd69dc-b400-4fda-8b33-77b85fc879bb','08dd69da-a419-4251-87fb-eb8f4a8626c4','08dd69dc-0f21-426b-81dc-1d9a84f34f51','DEVICE-003','DV003-C08dd','2025-03-08 00:00:00.000000','VIENMINH','AVAILABLE','Version 3',5,'DEVICE-250323-000004','ADMIN','2025-03-23 14:31:18.998577',NULL,NULL,'customer2','2025-03-23 14:36:02.072288',0),('08dd69dc-b769-4b92-8337-5e18aeffa439','08dd69da-a419-4251-87fb-eb8f4a8626c4','08dd69dc-1f4f-4876-84ea-b5252efa80fb','DEVICE-003','DV003-C08dd','2025-03-08 00:00:00.000000','VIENMINH','AVAILABLE','Version 3',5,'DEVICE-250323-000005','ADMIN','2025-03-23 14:31:24.732024',NULL,NULL,NULL,NULL,0);
/*!40000 ALTER TABLE `devices` ENABLE KEYS */;

--
-- Dumping data for table `employeefaces`
--

/*!40000 ALTER TABLE `employeefaces` DISABLE KEYS */;
/*!40000 ALTER TABLE `employeefaces` ENABLE KEYS */;

--
-- Dumping data for table `employees`
--

/*!40000 ALTER TABLE `employees` DISABLE KEYS */;
/*!40000 ALTER TABLE `employees` ENABLE KEYS */;

--
-- Dumping data for table `employeeschedules`
--

/*!40000 ALTER TABLE `employeeschedules` DISABLE KEYS */;
/*!40000 ALTER TABLE `employeeschedules` ENABLE KEYS */;

--
-- Dumping data for table `gatedevices`
--

/*!40000 ALTER TABLE `gatedevices` DISABLE KEYS */;
INSERT INTO `gatedevices` (`Id`, `DeviceID`, `GateID`, `AssignedQuantity`, `InstalledBy`, `Code`, `CreatedBy`, `CreatedDate`, `StartDate`, `EndDate`, `LastUpdatedBy`, `LastUpdatedDate`, `IsDeleted`) VALUES ('08dd69dd-3524-4186-8829-66fe178c6cca','08dd69dc-b400-4fda-8b33-77b85fc879bb','08dd69db-1fd8-45cf-85b1-4c650ee19436',3,'customer2',NULL,'customer2','2025-03-23 14:34:55.667368','2025-03-26 00:00:00.000000','2026-03-23 07:29:25.092651','customer2','2025-03-23 14:35:39.838681',1),('08dd69dd-5cb8-409a-89cf-33281adb2ae5','08dd69dc-b400-4fda-8b33-77b85fc879bb','08dd69db-1fd8-45cf-85b1-4c650ee19436',2,'customer2',NULL,'customer2','2025-03-23 14:36:02.072288','2025-03-28 00:00:00.000000','2026-03-23 07:29:25.092651',NULL,NULL,0);
/*!40000 ALTER TABLE `gatedevices` ENABLE KEYS */;

--
-- Dumping data for table `gates`
--

/*!40000 ALTER TABLE `gates` DISABLE KEYS */;
INSERT INTO `gates` (`Id`, `GateName`, `Status`, `Model`, `TotalQuantity`, `Code`, `CreatedBy`, `CreatedDate`, `StartDate`, `EndDate`, `LastUpdatedBy`, `LastUpdatedDate`, `IsDeleted`) VALUES ('08dd69db-13ce-4b4f-830e-3f284d6942e1','GATE-001','ACTIVE','Version01',10,'GATE-250323-000001','customer2','2025-03-23 14:19:40.751025',NULL,NULL,NULL,NULL,0),('08dd69db-1a00-4a0e-8912-5df858ca2699','GATE-002','ACTIVE','Version02',100,'GATE-250323-000002','customer2','2025-03-23 14:19:51.148033',NULL,NULL,'customer2','2025-03-23 14:20:21.606009',0),('08dd69db-1fd8-45cf-85b1-4c650ee19436','GATE-003','ACTIVE','Version03',100,'GATE-250323-000003','customer2','2025-03-23 14:20:00.950467',NULL,NULL,'customer2','2025-03-23 14:35:54.973153',0);
/*!40000 ALTER TABLE `gates` ENABLE KEYS */;

--
-- Dumping data for table `invoices`
--

/*!40000 ALTER TABLE `invoices` DISABLE KEYS */;
/*!40000 ALTER TABLE `invoices` ENABLE KEYS */;

--
-- Dumping data for table `locations`
--

/*!40000 ALTER TABLE `locations` DISABLE KEYS */;
INSERT INTO `locations` (`Id`, `CompanyID`, `Address`, `City`, `District`, `Code`, `CreatedBy`, `CreatedDate`, `StartDate`, `EndDate`, `LastUpdatedBy`, `LastUpdatedDate`, `IsDeleted`) VALUES ('08dd69dc-0f26-4968-88f6-27bb92a574f4','08dd69dc-0f21-426b-81dc-1d9a84f34f51','413/40A Lê Văn Quới','Hồ Chí Minh','Bình Tân','LOCATION-250323-000001','customer2','2025-03-23 07:26:42.395513',NULL,NULL,'customer2','2025-03-23 07:26:42.395514',0),('08dd69dc-1f50-42e4-8ccb-4b5e9cf9bd50','08dd69dc-1f4f-4876-84ea-b5252efa80fb','Railroad Avenue','York','Bình Tân','LOCATION-250323-000002','customer2','2025-03-23 07:27:09.549305',NULL,NULL,'customer2','2025-03-23 07:27:09.549305',0);
/*!40000 ALTER TABLE `locations` ENABLE KEYS */;

--
-- Dumping data for table `maintenancegates`
--

/*!40000 ALTER TABLE `maintenancegates` DISABLE KEYS */;
/*!40000 ALTER TABLE `maintenancegates` ENABLE KEYS */;

--
-- Dumping data for table `notifications`
--

/*!40000 ALTER TABLE `notifications` DISABLE KEYS */;
INSERT INTO `notifications` (`Id`, `UserId`, `OrderId`, `NotificationType`, `Title`, `Message`, `IsRead`, `IsDismissed`, `Code`, `CreatedBy`, `CreatedDate`, `StartDate`, `EndDate`, `LastUpdatedBy`, `LastUpdatedDate`, `IsDeleted`) VALUES ('08dd69dd-352f-4ed9-8350-cca90c92a33e','08dd69da-9743-4fb2-861e-f8156db071d8',NULL,0,'Phân công thiết bị theo lô hoàn tất','Đã phân công 1 thiết bị cho cổng GATE-003, bắt đầu từ ngày 26/03/2025.',1,0,NULL,NULL,'2025-03-23 07:34:55.746940',NULL,'2025-03-30 07:34:55.746983',NULL,NULL,0),('08dd69dd-5cbb-400d-8b04-d8672f47b787','08dd69da-9743-4fb2-861e-f8156db071d8',NULL,0,'Phân công thiết bị theo lô hoàn tất','Đã phân công 1 thiết bị cho cổng GATE-003, bắt đầu từ ngày 28/03/2025.',1,0,NULL,NULL,'2025-03-23 07:36:02.092617',NULL,'2025-03-30 07:36:02.092618',NULL,NULL,0);
/*!40000 ALTER TABLE `notifications` ENABLE KEYS */;

--
-- Dumping data for table `orders`
--

/*!40000 ALTER TABLE `orders` DISABLE KEYS */;
INSERT INTO `orders` (`Id`, `UserID`, `TotalPrice`, `TotalMinEmployees`, `TotalMaxEmployees`, `TotalDevices`, `OrderType`, `OrderStatus`, `CompanyId`, `Code`, `CreatedBy`, `CreatedDate`, `StartDate`, `EndDate`, `LastUpdatedBy`, `LastUpdatedDate`, `IsDeleted`) VALUES ('85a07897-0f1d-4c9c-bbc3-e4dedfc05607','08dd69da-a419-4251-87fb-eb8f4a8626c4',72000000,10,20,10,'NEW','COMPLETED','08dd69dc-1f4f-4876-84ea-b5252efa80fb','ORD-23032025-000001','customer2','2025-03-23 07:28:01.607514','2025-03-23 07:28:01.603489','2026-03-23 07:28:01.603489','customer2','2025-03-23 07:28:01.607515',0),('c01c2cd9-dc1a-46a8-bf68-941cbb6555d0','08dd69da-a419-4251-87fb-eb8f4a8626c4',72000000,10,20,5,'NEW','COMPLETED','08dd69dc-0f21-426b-81dc-1d9a84f34f51','ORD-23032025-000002','customer2','2025-03-23 07:29:25.092668','2025-03-23 07:29:25.092651','2026-03-23 07:29:25.092651','customer2','2025-03-23 07:29:25.092668',0);
/*!40000 ALTER TABLE `orders` ENABLE KEYS */;

--
-- Dumping data for table `ordersubscription`
--

/*!40000 ALTER TABLE `ordersubscription` DISABLE KEYS */;
INSERT INTO `ordersubscription` (`OrderId`, `SubscriptionId`, `Id`, `Code`, `CreatedBy`, `CreatedDate`, `StartDate`, `EndDate`, `LastUpdatedBy`, `LastUpdatedDate`, `IsDeleted`) VALUES ('85a07897-0f1d-4c9c-bbc3-e4dedfc05607','01416c13-d538-40a5-a120-ff1f05adfff6','00000000-0000-0000-0000-000000000000',NULL,NULL,NULL,NULL,NULL,NULL,NULL,0),('c01c2cd9-dc1a-46a8-bf68-941cbb6555d0','01416c13-d538-40a5-a120-ff1f05adfff6','00000000-0000-0000-0000-000000000000',NULL,NULL,NULL,NULL,NULL,NULL,NULL,0);
/*!40000 ALTER TABLE `ordersubscription` ENABLE KEYS */;

--
-- Dumping data for table `organizationmembers`
--

/*!40000 ALTER TABLE `organizationmembers` DISABLE KEYS */;
/*!40000 ALTER TABLE `organizationmembers` ENABLE KEYS */;

--
-- Dumping data for table `organizations`
--

/*!40000 ALTER TABLE `organizations` DISABLE KEYS */;
INSERT INTO `organizations` (`Id`, `UserID`, `Status`, `OrganizationName`, `Address`, `Email`, `PhoneNumber`, `TaxCode`, `Code`, `CreatedBy`, `CreatedDate`, `StartDate`, `EndDate`, `LastUpdatedBy`, `LastUpdatedDate`, `IsDeleted`) VALUES ('f6189264-01b4-4b7f-80dd-aec23282f736','08dd69da-9f3a-4f12-8833-c73c5a06aa33','1','Tech Corp','123 Main St','contact@techcorp.com','0923456789','TAX123456',NULL,NULL,'2025-03-23 14:18:26.000000',NULL,NULL,NULL,NULL,0),('f6189264-01b4-4b7f-80dd-aec23282f747','08dd69da-9f3a-4f12-8833-c73c5a06aa33','1','Smart Solutions','789 Innovation St','info@smartsolutions.com','0987654321','TAX789012',NULL,NULL,'2025-03-23 14:18:26.000000',NULL,NULL,NULL,NULL,0),('f6189264-01b4-4b7f-80dd-aec23282f753','08dd69da-a419-4251-87fb-eb8f4a8626c4','1','Green Building Corp','321 Eco Street','contact@greenbuilding.com','0934567890','TAX345678',NULL,NULL,'2025-03-23 14:18:26.000000',NULL,NULL,NULL,NULL,0),('f6189264-01b4-4b7f-80dd-aec23282f759','08dd69da-a419-4251-87fb-eb8f4a8626c4','1','Data Security Solutions','999 Cyber Street','info@datasecurity.com','0912345678','TAX901234',NULL,NULL,'2025-03-23 14:18:26.000000',NULL,NULL,NULL,NULL,0);
/*!40000 ALTER TABLE `organizations` ENABLE KEYS */;

--
-- Dumping data for table `payments`
--

/*!40000 ALTER TABLE `payments` DISABLE KEYS */;
INSERT INTO `payments` (`Id`, `Amount`, `UserId`, `OrderId`, `PersonName`, `Status`, `Method`, `OrderInfo`, `Code`, `CreatedBy`, `CreatedDate`, `StartDate`, `EndDate`, `LastUpdatedBy`, `LastUpdatedDate`, `IsDeleted`) VALUES ('b52837e4-b568-490f-a1c2-c6f2b5cefe5b',72000000,'08dd69da-a419-4251-87fb-eb8f4a8626c4','85a07897-0f1d-4c9c-bbc3-e4dedfc05607','customer2','COMPLETED',0,'','PAY-23032025-a171d4',NULL,'2025-03-23 07:28:20.869268',NULL,NULL,NULL,NULL,0),('bf902ce0-5328-42a6-991e-5706811e877f',72000000,'08dd69da-a419-4251-87fb-eb8f4a8626c4','c01c2cd9-dc1a-46a8-bf68-941cbb6555d0','customer2','COMPLETED',1,'','PAY-23032025-000002',NULL,'2025-03-23 07:29:33.837095',NULL,NULL,NULL,NULL,0);
/*!40000 ALTER TABLE `payments` ENABLE KEYS */;

--
-- Dumping data for table `refreshtokens`
--

/*!40000 ALTER TABLE `refreshtokens` DISABLE KEYS */;
/*!40000 ALTER TABLE `refreshtokens` ENABLE KEYS */;

--
-- Dumping data for table `roles`
--

/*!40000 ALTER TABLE `roles` DISABLE KEYS */;
INSERT INTO `roles` (`Id`, `RoleName`, `Code`, `CreatedBy`, `CreatedDate`, `StartDate`, `EndDate`, `LastUpdatedBy`, `LastUpdatedDate`, `IsDeleted`) VALUES ('8d547480-fe3f-4dbd-9f70-6833afd08de8','EMPLOYEE',NULL,NULL,NULL,NULL,NULL,NULL,NULL,0),('d49400d4-4bfe-482c-8518-2e431a8144fb','CUSTOMER',NULL,NULL,NULL,NULL,NULL,NULL,NULL,0),('dd3de826-bb2a-427f-bd2b-a30a12d248a5','ADMIN',NULL,NULL,NULL,NULL,NULL,NULL,NULL,0),('ffd7780d-c847-40b9-8c32-0199c24a8a79','MANAGER',NULL,NULL,NULL,NULL,NULL,NULL,NULL,0);
/*!40000 ALTER TABLE `roles` ENABLE KEYS */;

--
-- Dumping data for table `roomgates`
--

/*!40000 ALTER TABLE `roomgates` DISABLE KEYS */;
INSERT INTO `roomgates` (`Id`, `GateID`, `RoomID`, `AssignedQuantity`, `InstalledBy`, `Code`, `CreatedBy`, `CreatedDate`, `StartDate`, `EndDate`, `LastUpdatedBy`, `LastUpdatedDate`, `IsDeleted`) VALUES ('08dd69dd-1ac7-42ca-89d2-e20d3e4fc45a','08dd69db-1fd8-45cf-85b1-4c650ee19436','08dd69dc-f036-4979-889f-45c5938b5740',1,'customer2',NULL,'customer2','2025-03-23 14:34:11.438513',NULL,NULL,'customer2','2025-03-23 14:35:45.961813',1),('08dd69dd-1aca-41ae-8829-1ed059e10051','08dd69db-1fd8-45cf-85b1-4c650ee19436','08dd69dd-0cf1-4915-8050-46a03ce4f12f',1,'customer2',NULL,'customer2','2025-03-23 14:34:11.438513',NULL,NULL,'customer2','2025-03-23 14:35:48.745831',1),('08dd69dd-587c-4aec-8f2a-8e1d816756ff','08dd69db-1fd8-45cf-85b1-4c650ee19436','08dd69dc-f036-4979-889f-45c5938b5740',2,'customer2',NULL,'customer2','2025-03-23 14:35:54.973153',NULL,NULL,NULL,NULL,0);
/*!40000 ALTER TABLE `roomgates` ENABLE KEYS */;

--
-- Dumping data for table `rooms`
--

/*!40000 ALTER TABLE `rooms` DISABLE KEYS */;
INSERT INTO `rooms` (`Id`, `LocationID`, `RoomNumber`, `Description`, `RoomType`, `Capacity`, `Floor`, `Code`, `CreatedBy`, `CreatedDate`, `StartDate`, `EndDate`, `LastUpdatedBy`, `LastUpdatedDate`, `IsDeleted`) VALUES ('08dd69dc-f036-4979-889f-45c5938b5740','08dd69dc-0f26-4968-88f6-27bb92a574f4','R001','hihihi','OFFICE',10,'1st','ROOM-250323-000001',NULL,'2025-03-23 14:33:00.027663',NULL,NULL,NULL,NULL,0),('08dd69dd-0cf1-4915-8050-46a03ce4f12f','08dd69dc-1f50-42e4-8ccb-4b5e9cf9bd50','L01','hihihi','OFFICE',20,'2st','ROOM-250323-000002',NULL,'2025-03-23 14:33:48.232466',NULL,NULL,NULL,NULL,0);
/*!40000 ALTER TABLE `rooms` ENABLE KEYS */;

--
-- Dumping data for table `subscriptions`
--

/*!40000 ALTER TABLE `subscriptions` DISABLE KEYS */;
INSERT INTO `subscriptions` (`Id`, `CompanyTypeID`, `ParentSubscriptionId`, `SubscriptionName`, `PackageType`, `SubscriptionType`, `MinEmployees`, `MaxEmployees`, `Description`, `DeviceCount`, `BasePrice`, `DurationMonths`, `Code`, `CreatedBy`, `CreatedDate`, `StartDate`, `EndDate`, `LastUpdatedBy`, `LastUpdatedDate`, `IsDeleted`) VALUES ('01416c13-d538-40a5-a120-ff1f05adfff6','08dd69db-a589-43a3-86fa-8ff2a1779d44',NULL,'SMALL','BASIC',NULL,10,20,'string',5,72000000,12,NULL,'admin','2025-03-23 14:25:04.566910',NULL,NULL,'admin',NULL,0),('c766bc6c-c8be-44a3-86ac-916a769a64a0','08dd69db-a589-43a3-86fa-8ff2a1779d44',NULL,'SMALL','BASIC',NULL,10,20,'string',5,6000000,1,NULL,'admin','2025-03-23 14:25:04.566906',NULL,NULL,'admin',NULL,0);
/*!40000 ALTER TABLE `subscriptions` ENABLE KEYS */;

--
-- Dumping data for table `supporttickets`
--

/*!40000 ALTER TABLE `supporttickets` DISABLE KEYS */;
/*!40000 ALTER TABLE `supporttickets` ENABLE KEYS */;

--
-- Dumping data for table `userdevices`
--

/*!40000 ALTER TABLE `userdevices` DISABLE KEYS */;
INSERT INTO `userdevices` (`Id`, `UserID`, `DeviceID`, `AssignedQuantity`, `AssignmentDate`, `Code`, `CreatedBy`, `CreatedDate`, `StartDate`, `EndDate`, `LastUpdatedBy`, `LastUpdatedDate`, `IsDeleted`) VALUES ('08dd69dc-b402-46b9-8d19-761950ef17e9','08dd69da-a419-4251-87fb-eb8f4a8626c4','08dd69dc-b400-4fda-8b33-77b85fc879bb',5,'2025-03-23 14:31:18.998577',NULL,'ADMIN','2025-03-23 14:31:18.998577',NULL,NULL,NULL,NULL,0),('08dd69dc-b769-4c3d-858b-98a175dbda00','08dd69da-a419-4251-87fb-eb8f4a8626c4','08dd69dc-b769-4b92-8337-5e18aeffa439',5,'2025-03-23 14:31:24.732024',NULL,'ADMIN','2025-03-23 14:31:24.732024',NULL,NULL,NULL,NULL,0);
/*!40000 ALTER TABLE `userdevices` ENABLE KEYS */;

--
-- Dumping data for table `userroles`
--

/*!40000 ALTER TABLE `userroles` DISABLE KEYS */;
INSERT INTO `userroles` (`RoleID`, `UserID`, `Id`, `Code`, `CreatedBy`, `CreatedDate`, `StartDate`, `EndDate`, `LastUpdatedBy`, `LastUpdatedDate`, `IsDeleted`) VALUES ('d49400d4-4bfe-482c-8518-2e431a8144fb','08dd69da-9743-4fb2-861e-f8156db071d8','08dd69da-9743-4fb2-861e-f8156db071d8',NULL,NULL,NULL,NULL,NULL,NULL,NULL,1),('dd3de826-bb2a-427f-bd2b-a30a12d248a5','08dd69da-9743-4fb2-861e-f8156db071d8','08dd69da-9743-4fb2-861e-f8156db071d8',NULL,NULL,NULL,NULL,NULL,NULL,NULL,0),('d49400d4-4bfe-482c-8518-2e431a8144fb','08dd69da-9f3a-4f12-8833-c73c5a06aa33','08dd69da-9f3a-4f12-8833-c73c5a06aa33',NULL,NULL,NULL,NULL,NULL,NULL,NULL,0),('d49400d4-4bfe-482c-8518-2e431a8144fb','08dd69da-a419-4251-87fb-eb8f4a8626c4','08dd69da-a419-4251-87fb-eb8f4a8626c4',NULL,NULL,NULL,NULL,NULL,NULL,NULL,0);
/*!40000 ALTER TABLE `userroles` ENABLE KEYS */;

--
-- Dumping data for table `users`
--

/*!40000 ALTER TABLE `users` DISABLE KEYS */;
INSERT INTO `users` (`Id`, `PersonName`, `Email`, `PasswordHash`, `DateOfBirth`, `Gender`, `PhoneNumber`, `Address`, `IsActive`, `Code`, `CreatedBy`, `CreatedDate`, `StartDate`, `EndDate`, `LastUpdatedBy`, `LastUpdatedDate`, `IsDeleted`) VALUES ('08dd69da-9743-4fb2-861e-f8156db071d8','admin','admin@gmail.com','$2a$11$ImDGs83joih0jWTUDhdxGuYpU0Hlb5QX.bt2zW9W6djl1iXyjZqOq','2025-03-23 07:15:51.353000','string','string','string',1,NULL,NULL,NULL,NULL,NULL,NULL,NULL,0),('08dd69da-9f3a-4f12-8833-c73c5a06aa33','customer','customer@gmail.com','$2a$11$2m8zd/dpuANfZ0g5iurgfOmFOkeDOEdGIdU0THpctcp7ZElZ8O3o2','2025-03-23 07:15:51.353000','string','string','string',1,NULL,NULL,NULL,NULL,NULL,NULL,NULL,0),('08dd69da-a419-4251-87fb-eb8f4a8626c4','customer2','customer2@gmail.com','$2a$11$xgSm3dN/S5mp5hXl.ITK4ui4QJmM2JIaKqxiLo4SO79h.ZQKW0NRW','2025-03-23 07:15:51.353000','string','string','string',1,NULL,NULL,NULL,NULL,NULL,NULL,NULL,0);
/*!40000 ALTER TABLE `users` ENABLE KEYS */;
/*!40103 SET TIME_ZONE=@OLD_TIME_ZONE */;

/*!40101 SET SQL_MODE=@OLD_SQL_MODE */;
/*!40014 SET FOREIGN_KEY_CHECKS=@OLD_FOREIGN_KEY_CHECKS */;
/*!40014 SET UNIQUE_CHECKS=@OLD_UNIQUE_CHECKS */;
/*!40101 SET CHARACTER_SET_CLIENT=@OLD_CHARACTER_SET_CLIENT */;
/*!40101 SET CHARACTER_SET_RESULTS=@OLD_CHARACTER_SET_RESULTS */;
/*!40101 SET COLLATION_CONNECTION=@OLD_COLLATION_CONNECTION */;
/*!40111 SET SQL_NOTES=@OLD_SQL_NOTES */;

-- Dump completed on 2025-03-23 18:13:19
