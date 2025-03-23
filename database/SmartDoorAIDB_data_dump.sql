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
INSERT INTO `__efmigrationshistory` (`MigrationId`, `ProductVersion`) VALUES ('20250323112438_Initial','8.0.2');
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
/*!40000 ALTER TABLE `companytypes` ENABLE KEYS */;

--
-- Dumping data for table `devices`
--

/*!40000 ALTER TABLE `devices` DISABLE KEYS */;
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
/*!40000 ALTER TABLE `gatedevices` ENABLE KEYS */;

--
-- Dumping data for table `gates`
--

/*!40000 ALTER TABLE `gates` DISABLE KEYS */;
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
/*!40000 ALTER TABLE `notifications` ENABLE KEYS */;

--
-- Dumping data for table `orders`
--

/*!40000 ALTER TABLE `orders` DISABLE KEYS */;
/*!40000 ALTER TABLE `orders` ENABLE KEYS */;

--
-- Dumping data for table `ordersubscription`
--

/*!40000 ALTER TABLE `ordersubscription` DISABLE KEYS */;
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
/*!40000 ALTER TABLE `organizations` ENABLE KEYS */;

--
-- Dumping data for table `payments`
--

/*!40000 ALTER TABLE `payments` DISABLE KEYS */;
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
/*!40000 ALTER TABLE `roles` ENABLE KEYS */;

--
-- Dumping data for table `roomgates`
--

/*!40000 ALTER TABLE `roomgates` DISABLE KEYS */;
/*!40000 ALTER TABLE `roomgates` ENABLE KEYS */;

--
-- Dumping data for table `rooms`
--

/*!40000 ALTER TABLE `rooms` DISABLE KEYS */;
/*!40000 ALTER TABLE `rooms` ENABLE KEYS */;

--
-- Dumping data for table `subscriptions`
--

/*!40000 ALTER TABLE `subscriptions` DISABLE KEYS */;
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
/*!40000 ALTER TABLE `userdevices` ENABLE KEYS */;

--
-- Dumping data for table `userroles`
--

/*!40000 ALTER TABLE `userroles` DISABLE KEYS */;
/*!40000 ALTER TABLE `userroles` ENABLE KEYS */;

--
-- Dumping data for table `users`
--

/*!40000 ALTER TABLE `users` DISABLE KEYS */;
/*!40000 ALTER TABLE `users` ENABLE KEYS */;
/*!40103 SET TIME_ZONE=@OLD_TIME_ZONE */;

/*!40101 SET SQL_MODE=@OLD_SQL_MODE */;
/*!40014 SET FOREIGN_KEY_CHECKS=@OLD_FOREIGN_KEY_CHECKS */;
/*!40014 SET UNIQUE_CHECKS=@OLD_UNIQUE_CHECKS */;
/*!40101 SET CHARACTER_SET_CLIENT=@OLD_CHARACTER_SET_CLIENT */;
/*!40101 SET CHARACTER_SET_RESULTS=@OLD_CHARACTER_SET_RESULTS */;
/*!40101 SET COLLATION_CONNECTION=@OLD_COLLATION_CONNECTION */;
/*!40111 SET SQL_NOTES=@OLD_SQL_NOTES */;

-- Dump completed on 2025-03-23 18:25:59
