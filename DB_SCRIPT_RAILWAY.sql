-- MySQL dump 10.13  Distrib 8.0.46, for Win64 (x86_64)
--
-- Host: localhost    Database: saraagrodb
-- ------------------------------------------------------
-- Server version	8.0.46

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
-- Table structure for table `__efmigrationshistory`
--

DROP TABLE IF EXISTS `__efmigrationshistory`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `__efmigrationshistory` (
  `MigrationId` varchar(150) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci NOT NULL,
  `ProductVersion` varchar(32) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci NOT NULL,
  PRIMARY KEY (`MigrationId`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `__efmigrationshistory`
--

LOCK TABLES `__efmigrationshistory` WRITE;
/*!40000 ALTER TABLE `__efmigrationshistory` DISABLE KEYS */;
INSERT INTO `__efmigrationshistory` VALUES ('20260823085043_InitialCreate','9.0.19'),('20260823103305_AddClientCity','9.0.19'),('20260824055413_AddBillingModule','9.0.19'),('20260904194714_AddExpenseManagement','9.0.19');
/*!40000 ALTER TABLE `__efmigrationshistory` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `billpayments`
--

DROP TABLE IF EXISTS `billpayments`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `billpayments` (
  `Id` int NOT NULL AUTO_INCREMENT,
  `ClientId` int NOT NULL,
  `BillId` int NOT NULL,
  `CustomerId` int NOT NULL,
  `PaymentDate` datetime(6) NOT NULL,
  `Amount` decimal(12,2) NOT NULL,
  `PaymentMode` varchar(30) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci NOT NULL,
  `ReferenceNumber` varchar(100) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci NOT NULL,
  `Notes` varchar(500) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci NOT NULL,
  `CreatedAt` datetime(6) NOT NULL,
  PRIMARY KEY (`Id`),
  KEY `IX_BillPayments_BillId` (`BillId`),
  KEY `IX_BillPayments_ClientId_BillId` (`ClientId`,`BillId`),
  KEY `IX_BillPayments_CustomerId` (`CustomerId`),
  CONSTRAINT `FK_BillPayments_Bills_BillId` FOREIGN KEY (`BillId`) REFERENCES `bills` (`Id`) ON DELETE CASCADE,
  CONSTRAINT `FK_BillPayments_Clients_ClientId` FOREIGN KEY (`ClientId`) REFERENCES `clients` (`Id`) ON DELETE RESTRICT,
  CONSTRAINT `FK_BillPayments_Customers_CustomerId` FOREIGN KEY (`CustomerId`) REFERENCES `customers` (`Id`) ON DELETE RESTRICT
) ENGINE=InnoDB AUTO_INCREMENT=4 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `billpayments`
--

LOCK TABLES `billpayments` WRITE;
/*!40000 ALTER TABLE `billpayments` DISABLE KEYS */;
INSERT INTO `billpayments` VALUES (1,1,2,2,'2026-08-27 00:00:00.000000',38.00,'Cash','','na','2026-08-27 05:10:33.669757'),(2,1,3,4,'2026-09-06 00:00:00.000000',155.00,'UPI','','','2026-09-05 18:33:54.844969'),(3,1,4,1,'2026-09-06 00:00:00.000000',100.00,'UPI','','','2026-09-05 18:34:15.845715');
/*!40000 ALTER TABLE `billpayments` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `bills`
--

DROP TABLE IF EXISTS `bills`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `bills` (
  `Id` int NOT NULL AUTO_INCREMENT,
  `ClientId` int NOT NULL,
  `CustomerId` int NOT NULL,
  `BillNumber` varchar(50) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci NOT NULL,
  `FromDate` datetime(6) NOT NULL,
  `ToDate` datetime(6) NOT NULL,
  `MilkAmount` decimal(12,2) NOT NULL,
  `PreviousOutstanding` decimal(12,2) NOT NULL,
  `TotalPayable` decimal(12,2) NOT NULL,
  `PaidAmount` decimal(12,2) NOT NULL,
  `BalanceAmount` decimal(12,2) NOT NULL,
  `Status` varchar(30) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci NOT NULL,
  `CreatedAt` datetime(6) NOT NULL,
  `UpdatedAt` datetime(6) DEFAULT NULL,
  PRIMARY KEY (`Id`),
  UNIQUE KEY `IX_Bills_ClientId_BillNumber` (`ClientId`,`BillNumber`),
  UNIQUE KEY `IX_Bills_ClientId_CustomerId_FromDate_ToDate` (`ClientId`,`CustomerId`,`FromDate`,`ToDate`),
  KEY `IX_Bills_CustomerId` (`CustomerId`),
  CONSTRAINT `FK_Bills_Clients_ClientId` FOREIGN KEY (`ClientId`) REFERENCES `clients` (`Id`) ON DELETE RESTRICT,
  CONSTRAINT `FK_Bills_Customers_CustomerId` FOREIGN KEY (`CustomerId`) REFERENCES `customers` (`Id`) ON DELETE RESTRICT
) ENGINE=InnoDB AUTO_INCREMENT=6 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `bills`
--

LOCK TABLES `bills` WRITE;
/*!40000 ALTER TABLE `bills` DISABLE KEYS */;
INSERT INTO `bills` VALUES (1,1,1,'BILL-2026-0001','2026-07-01 00:00:00.000000','2026-08-27 00:00:00.000000',0.00,0.00,0.00,0.00,0.00,'Paid','2026-08-27 04:40:53.556831',NULL),(2,1,2,'BILL-2026-0002','2026-07-01 00:00:00.000000','2026-08-27 00:00:00.000000',38.00,0.00,38.00,38.00,0.00,'Paid','2026-08-27 05:10:22.126446','2026-08-27 05:10:33.688043'),(3,1,4,'BILL-2026-0003','2026-08-01 00:00:00.000000','2026-09-06 00:00:00.000000',155.00,0.00,155.00,155.00,0.00,'Paid','2026-09-05 18:33:39.632159','2026-09-05 18:33:54.865784'),(4,1,1,'BILL-2026-0004','2026-08-01 00:00:00.000000','2026-09-06 00:00:00.000000',187.00,0.00,187.00,100.00,87.00,'PartiallyPaid','2026-09-05 18:34:05.108688','2026-09-05 18:34:15.845941'),(5,1,1,'BILL-2026-0005','2026-09-01 00:00:00.000000','2026-09-06 00:00:00.000000',76.00,0.00,76.00,0.00,76.00,'Unpaid','2026-09-05 18:34:58.651887',NULL);
/*!40000 ALTER TABLE `bills` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `clients`
--

DROP TABLE IF EXISTS `clients`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `clients` (
  `Id` int NOT NULL AUTO_INCREMENT,
  `Name` varchar(150) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci NOT NULL,
  `Code` varchar(50) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci DEFAULT NULL,
  `PhoneNumber` varchar(20) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci DEFAULT NULL,
  `Email` varchar(150) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci DEFAULT NULL,
  `IsActive` tinyint(1) NOT NULL,
  `CreatedAt` datetime(6) NOT NULL,
  `UpdatedAt` datetime(6) DEFAULT NULL,
  `City` longtext CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci,
  PRIMARY KEY (`Id`),
  UNIQUE KEY `IX_Clients_Code` (`Code`)
) ENGINE=InnoDB AUTO_INCREMENT=2 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `clients`
--

LOCK TABLES `clients` WRITE;
/*!40000 ALTER TABLE `clients` DISABLE KEYS */;
INSERT INTO `clients` VALUES (1,'Sara Agro',NULL,'8530013777','ishan@gmail.com',1,'2026-08-24 17:48:55.032606',NULL,'Digraj');
/*!40000 ALTER TABLE `clients` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `customers`
--

DROP TABLE IF EXISTS `customers`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `customers` (
  `Id` int NOT NULL AUTO_INCREMENT,
  `ClientId` int NOT NULL,
  `RateGroupId` int NOT NULL,
  `CustomerCode` varchar(50) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci NOT NULL,
  `FullName` varchar(150) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci NOT NULL,
  `MobileNumber` varchar(20) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci NOT NULL,
  `Address` varchar(500) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci NOT NULL,
  `IsActive` tinyint(1) NOT NULL,
  `CreatedAt` datetime(6) NOT NULL,
  `UpdatedAt` datetime(6) DEFAULT NULL,
  PRIMARY KEY (`Id`),
  UNIQUE KEY `IX_Customers_ClientId_CustomerCode` (`ClientId`,`CustomerCode`),
  UNIQUE KEY `IX_Customers_ClientId_MobileNumber` (`ClientId`,`MobileNumber`),
  KEY `IX_Customers_RateGroupId` (`RateGroupId`),
  CONSTRAINT `FK_Customers_Clients_ClientId` FOREIGN KEY (`ClientId`) REFERENCES `clients` (`Id`) ON DELETE RESTRICT,
  CONSTRAINT `FK_Customers_RateGroups_RateGroupId` FOREIGN KEY (`RateGroupId`) REFERENCES `rategroups` (`Id`) ON DELETE RESTRICT
) ENGINE=InnoDB AUTO_INCREMENT=5 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `customers`
--

LOCK TABLES `customers` WRITE;
/*!40000 ALTER TABLE `customers` DISABLE KEYS */;
INSERT INTO `customers` VALUES (1,1,1,'CUST001','ishan','8530013777','sangli',1,'2026-08-24 17:53:50.172001',NULL),(2,1,1,'CUST002','Salim','9545664786','sangli',1,'2026-08-27 05:02:28.431183',NULL),(3,1,1,'CUST003','Raju','9876543210','sangli',1,'2026-08-27 05:02:47.118097',NULL),(4,1,2,'CUST004','Hajilal','9876543211','Digraj',1,'2026-08-27 05:03:39.617216',NULL);
/*!40000 ALTER TABLE `customers` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `expenseaccounts`
--

DROP TABLE IF EXISTS `expenseaccounts`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `expenseaccounts` (
  `Id` int NOT NULL AUTO_INCREMENT,
  `ClientId` int NOT NULL,
  `Name` varchar(100) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci NOT NULL,
  `Description` varchar(500) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci DEFAULT NULL,
  `IsActive` tinyint(1) NOT NULL,
  `CreatedAt` datetime(6) NOT NULL,
  `UpdatedAt` datetime(6) DEFAULT NULL,
  PRIMARY KEY (`Id`),
  UNIQUE KEY `IX_ExpenseAccounts_ClientId_Name` (`ClientId`,`Name`),
  CONSTRAINT `FK_ExpenseAccounts_Clients_ClientId` FOREIGN KEY (`ClientId`) REFERENCES `clients` (`Id`) ON DELETE RESTRICT
) ENGINE=InnoDB AUTO_INCREMENT=2 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `expenseaccounts`
--

LOCK TABLES `expenseaccounts` WRITE;
/*!40000 ALTER TABLE `expenseaccounts` DISABLE KEYS */;
INSERT INTO `expenseaccounts` VALUES (1,1,'Cattle feed','Daily feed',1,'2026-09-05 07:17:59.252075',NULL);
/*!40000 ALTER TABLE `expenseaccounts` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `expenses`
--

DROP TABLE IF EXISTS `expenses`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `expenses` (
  `Id` int NOT NULL AUTO_INCREMENT,
  `ClientId` int NOT NULL,
  `ExpenseAccountId` int NOT NULL,
  `ExpenseDate` datetime(6) NOT NULL,
  `Amount` decimal(12,2) NOT NULL,
  `Description` varchar(500) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci DEFAULT NULL,
  `PaymentMode` varchar(30) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci NOT NULL,
  `ReferenceNumber` varchar(100) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci DEFAULT NULL,
  `CreatedAt` datetime(6) NOT NULL,
  `UpdatedAt` datetime(6) DEFAULT NULL,
  PRIMARY KEY (`Id`),
  KEY `IX_Expenses_ClientId_ExpenseAccountId_ExpenseDate` (`ClientId`,`ExpenseAccountId`,`ExpenseDate`),
  KEY `IX_Expenses_ClientId_ExpenseDate` (`ClientId`,`ExpenseDate`),
  KEY `IX_Expenses_ExpenseAccountId` (`ExpenseAccountId`),
  CONSTRAINT `FK_Expenses_Clients_ClientId` FOREIGN KEY (`ClientId`) REFERENCES `clients` (`Id`) ON DELETE RESTRICT,
  CONSTRAINT `FK_Expenses_ExpenseAccounts_ExpenseAccountId` FOREIGN KEY (`ExpenseAccountId`) REFERENCES `expenseaccounts` (`Id`) ON DELETE RESTRICT
) ENGINE=InnoDB AUTO_INCREMENT=2 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `expenses`
--

LOCK TABLES `expenses` WRITE;
/*!40000 ALTER TABLE `expenses` DISABLE KEYS */;
INSERT INTO `expenses` VALUES (1,1,1,'2026-09-05 00:00:00.000000',50.00,NULL,'Cash',NULL,'2026-09-05 07:20:44.547276',NULL);
/*!40000 ALTER TABLE `expenses` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `milkdistributions`
--

DROP TABLE IF EXISTS `milkdistributions`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `milkdistributions` (
  `Id` int NOT NULL AUTO_INCREMENT,
  `ClientId` int NOT NULL,
  `CustomerId` int NOT NULL,
  `RateMasterId` int NOT NULL,
  `DistributionDate` datetime(6) NOT NULL,
  `Session` varchar(1) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci NOT NULL,
  `MilkType` varchar(20) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci NOT NULL,
  `Quantity` decimal(10,2) NOT NULL,
  `Rate` decimal(10,2) NOT NULL,
  `Amount` decimal(12,2) NOT NULL,
  `CreatedAt` datetime(6) NOT NULL,
  PRIMARY KEY (`Id`),
  UNIQUE KEY `IX_MilkDistributions_ClientId_CustomerId_DistributionDate_Sessi~` (`ClientId`,`CustomerId`,`DistributionDate`,`Session`),
  KEY `IX_MilkDistributions_ClientId_DistributionDate_Session` (`ClientId`,`DistributionDate`,`Session`),
  KEY `IX_MilkDistributions_CustomerId` (`CustomerId`),
  KEY `IX_MilkDistributions_RateMasterId` (`RateMasterId`),
  CONSTRAINT `FK_MilkDistributions_Clients_ClientId` FOREIGN KEY (`ClientId`) REFERENCES `clients` (`Id`) ON DELETE RESTRICT,
  CONSTRAINT `FK_MilkDistributions_Customers_CustomerId` FOREIGN KEY (`CustomerId`) REFERENCES `customers` (`Id`) ON DELETE RESTRICT,
  CONSTRAINT `FK_MilkDistributions_RateMasters_RateMasterId` FOREIGN KEY (`RateMasterId`) REFERENCES `ratemasters` (`Id`) ON DELETE RESTRICT
) ENGINE=InnoDB AUTO_INCREMENT=8 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `milkdistributions`
--

LOCK TABLES `milkdistributions` WRITE;
/*!40000 ALTER TABLE `milkdistributions` DISABLE KEYS */;
INSERT INTO `milkdistributions` VALUES (1,1,4,2,'2026-08-27 00:00:00.000000','M','Buffalo',1.00,75.00,75.00,'2026-08-27 05:04:46.668352'),(2,1,3,3,'2026-08-27 00:00:00.000000','M','Cow',1.52,38.00,57.76,'2026-08-27 05:05:01.677312'),(3,1,1,4,'2026-08-27 00:00:00.000000','M','Buffalo',1.50,74.00,111.00,'2026-08-27 05:05:20.228902'),(4,1,2,3,'2026-08-27 00:00:00.000000','E','Cow',1.00,38.00,38.00,'2026-08-27 05:09:31.351718'),(5,1,2,3,'2026-08-28 00:00:00.000000','M','Cow',1.00,38.00,38.00,'2026-08-28 12:55:53.030587'),(6,1,4,1,'2026-09-05 00:00:00.000000','M','Cow',2.00,40.00,80.00,'2026-09-05 15:00:37.071399'),(7,1,1,3,'2026-09-05 00:00:00.000000','M','Cow',2.00,38.00,76.00,'2026-09-05 15:01:19.209758');
/*!40000 ALTER TABLE `milkdistributions` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `otpverifications`
--

DROP TABLE IF EXISTS `otpverifications`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `otpverifications` (
  `Id` int NOT NULL AUTO_INCREMENT,
  `MobileNumber` varchar(20) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci NOT NULL,
  `OtpHash` varchar(128) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci NOT NULL,
  `Purpose` varchar(50) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci NOT NULL,
  `ExpiresAt` datetime(6) NOT NULL,
  `AttemptCount` int NOT NULL,
  `IsVerified` tinyint(1) NOT NULL,
  `CreatedAt` datetime(6) NOT NULL,
  `VerifiedAt` datetime(6) DEFAULT NULL,
  PRIMARY KEY (`Id`),
  KEY `IX_OtpVerifications_ExpiresAt` (`ExpiresAt`),
  KEY `IX_OtpVerifications_MobileNumber_Purpose` (`MobileNumber`,`Purpose`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `otpverifications`
--

LOCK TABLES `otpverifications` WRITE;
/*!40000 ALTER TABLE `otpverifications` DISABLE KEYS */;
/*!40000 ALTER TABLE `otpverifications` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `rategroups`
--

DROP TABLE IF EXISTS `rategroups`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `rategroups` (
  `Id` int NOT NULL AUTO_INCREMENT,
  `ClientId` int NOT NULL,
  `Name` longtext CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci NOT NULL,
  `IsActive` tinyint(1) NOT NULL,
  `CreatedAt` datetime(6) NOT NULL,
  `UpdatedAt` datetime(6) DEFAULT NULL,
  PRIMARY KEY (`Id`),
  KEY `IX_RateGroups_ClientId` (`ClientId`),
  CONSTRAINT `FK_RateGroups_Clients_ClientId` FOREIGN KEY (`ClientId`) REFERENCES `clients` (`Id`) ON DELETE RESTRICT
) ENGINE=InnoDB AUTO_INCREMENT=3 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `rategroups`
--

LOCK TABLES `rategroups` WRITE;
/*!40000 ALTER TABLE `rategroups` DISABLE KEYS */;
INSERT INTO `rategroups` VALUES (1,1,'Sangli',1,'2026-08-24 17:50:47.887173',NULL),(2,1,'Digraj',1,'2026-08-24 17:50:54.502037',NULL);
/*!40000 ALTER TABLE `rategroups` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `ratemasters`
--

DROP TABLE IF EXISTS `ratemasters`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `ratemasters` (
  `Id` int NOT NULL AUTO_INCREMENT,
  `ClientId` int NOT NULL,
  `RateGroupId` int NOT NULL,
  `MilkType` varchar(20) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci NOT NULL,
  `Rate` decimal(10,2) NOT NULL,
  `EffectiveDate` datetime(6) NOT NULL,
  `IsActive` tinyint(1) NOT NULL,
  `CreatedAt` datetime(6) NOT NULL,
  `UpdatedAt` datetime(6) DEFAULT NULL,
  PRIMARY KEY (`Id`),
  KEY `IX_RateMasters_ClientId_RateGroupId_MilkType_EffectiveDate` (`ClientId`,`RateGroupId`,`MilkType`,`EffectiveDate`),
  KEY `IX_RateMasters_RateGroupId` (`RateGroupId`),
  CONSTRAINT `FK_RateMasters_Clients_ClientId` FOREIGN KEY (`ClientId`) REFERENCES `clients` (`Id`) ON DELETE RESTRICT,
  CONSTRAINT `FK_RateMasters_RateGroups_RateGroupId` FOREIGN KEY (`RateGroupId`) REFERENCES `rategroups` (`Id`) ON DELETE RESTRICT
) ENGINE=InnoDB AUTO_INCREMENT=5 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `ratemasters`
--

LOCK TABLES `ratemasters` WRITE;
/*!40000 ALTER TABLE `ratemasters` DISABLE KEYS */;
INSERT INTO `ratemasters` VALUES (1,1,2,'Cow',40.00,'2026-08-24 00:00:00.000000',1,'2026-08-24 17:51:48.879724',NULL),(2,1,2,'Buffalo',75.00,'2026-08-24 00:00:00.000000',1,'2026-08-24 17:51:57.822933',NULL),(3,1,1,'Cow',38.00,'2026-08-24 00:00:00.000000',1,'2026-08-24 17:52:07.707672',NULL),(4,1,1,'Buffalo',74.00,'2026-08-24 00:00:00.000000',1,'2026-08-24 17:52:17.916255',NULL);
/*!40000 ALTER TABLE `ratemasters` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `refreshtokens`
--

DROP TABLE IF EXISTS `refreshtokens`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `refreshtokens` (
  `Id` int NOT NULL AUTO_INCREMENT,
  `UserId` int NOT NULL,
  `TokenHash` varchar(128) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci NOT NULL,
  `ExpiresAt` datetime(6) NOT NULL,
  `CreatedAt` datetime(6) NOT NULL,
  `RevokedAt` datetime(6) DEFAULT NULL,
  PRIMARY KEY (`Id`),
  UNIQUE KEY `IX_RefreshTokens_TokenHash` (`TokenHash`),
  KEY `IX_RefreshTokens_UserId` (`UserId`),
  CONSTRAINT `FK_RefreshTokens_Users_UserId` FOREIGN KEY (`UserId`) REFERENCES `users` (`Id`) ON DELETE CASCADE
) ENGINE=InnoDB AUTO_INCREMENT=37 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `refreshtokens`
--

LOCK TABLES `refreshtokens` WRITE;
/*!40000 ALTER TABLE `refreshtokens` DISABLE KEYS */;
INSERT INTO `refreshtokens` VALUES (1,1,'4EBD79CD1E70CB2FD2519D899B4510087D861F20726AA1118FDE676316DFE60D','2026-08-31 17:49:29.506771','2026-08-24 17:49:29.506872',NULL),(2,1,'AAD7F536E378AFCA6493428465726D9BA822BA7BF74F4DBB5641F9FDE2643FBD','2026-08-31 18:05:22.168633','2026-08-24 18:05:22.168635',NULL),(3,1,'061DF5535183250BDC3F860C2BC157C024180B242DAE7DD71AEED439FFF63F90','2026-08-31 18:15:44.733138','2026-08-24 18:15:44.733139',NULL),(4,1,'FCC12945805CB55D061E651A01BF69F71CA3030C4225624E7FD5CC0B0A2C871B','2026-09-03 04:39:46.959565','2026-08-27 04:39:46.959680',NULL),(5,1,'9779D8E65AB4BEA0F0985C88A487D69B74D5D94D18D0F0D3F46109845B113642','2026-09-03 05:01:45.717199','2026-08-27 05:01:45.717281',NULL),(6,1,'FA2C578CF2D2F21054E5D33A0E891BAD03C59C9FEDF06F87B354F7C4FF7FEF2F','2026-09-03 06:20:35.922871','2026-08-27 06:20:35.923047',NULL),(7,1,'E9549649A6E6D1586633AB33D75F89550823A6EE526671D4E6A926A40B4E0B40','2026-09-03 06:24:36.920770','2026-08-27 06:24:36.920771',NULL),(8,1,'918D87CCC88A64E013AD019391E33DB4652C3345B317D4DD583267C3F313A8FB','2026-09-03 07:00:25.532930','2026-08-27 07:00:25.533075',NULL),(9,1,'FB387A5E339F45CB13B238FB5F112D8B7574B72A48DA672EFBCB429B84762CF8','2026-09-03 07:10:36.029681','2026-08-27 07:10:36.029784',NULL),(10,1,'95E2B55A5E25194C506D0890B4D5B650738AEAA3817623E72E943BB17D33B16F','2026-09-03 07:19:30.568612','2026-08-27 07:19:30.568613',NULL),(11,1,'3362EBC62A796AD95C2D9ED10B93CC91F478849334FD86BB4221404AEEFFED88','2026-09-03 07:53:59.970681','2026-08-27 07:53:59.970683',NULL),(12,1,'1E502ED1D5BBE32F9E5E75E3991FF362C03F997BD426E70F1D674BD3AF074EB4','2026-09-03 07:57:17.535787','2026-08-27 07:57:17.535866',NULL),(13,1,'CCC5770755E6F6AC2404856CCE1F54E4A4BADDB47D5F77FA88890D8F97C7036D','2026-09-03 08:02:01.790353','2026-08-27 08:02:01.790459',NULL),(14,1,'4165814560FC0F29467E876BEE71BCB72E3BA0A427F70CAC10059FAF260D16B0','2026-09-04 12:38:09.381010','2026-08-28 12:38:09.381121',NULL),(15,1,'56BDAB80FEFC638630EF52B7110423B065504B3BFE70DC0890F09C4C9810F6C1','2026-09-04 12:47:14.344757','2026-08-28 12:47:14.344757',NULL),(16,1,'FF14DE48DCBD24AE962F629250ED49372FC03F61E999EBE7565E741CD600D7EE','2026-09-04 12:50:35.161786','2026-08-28 12:50:35.161786',NULL),(17,1,'0F52E107DE318BE726C611F849186B8D0BE63EB49FBE7E9323D327EAAE33AE30','2026-09-04 12:52:43.663456','2026-08-28 12:52:43.663457',NULL),(18,1,'F9DD0E6265B0296F9813F6B86BB32159C89FA129AE55889BA0977311AF2257BC','2026-09-04 12:54:34.089446','2026-08-28 12:54:34.089447',NULL),(19,1,'D90E3BFD8F1AADBEA382B9AA029AF109FCB7EC3EAE95621C9704934E309D32F0','2026-09-08 03:32:34.192507','2026-09-01 03:32:34.192603',NULL),(20,1,'1745A55F11B6CA171849EFCB08047BA867281654CDD2AEA5BC7AC03731C3338B','2026-09-08 03:40:05.686075','2026-09-01 03:40:05.686075',NULL),(21,1,'1F459B0B7E35CC34C50C573B411A43BE6E6D2A500F9D9BC3EE120A04CF6F4D63','2026-09-08 03:45:39.393524','2026-09-01 03:45:39.393524',NULL),(22,1,'AAB3CBA4EF902192CBAEF84882D7C63B7B7027CE36BB2652BFF11E92E45D1A94','2026-09-08 03:47:36.919689','2026-09-01 03:47:36.919689',NULL),(23,1,'9E1B83F2952FFCF548E9679C5024CB1D0BCA1F8FE05B65E954BA828886784378','2026-09-08 03:50:18.339207','2026-09-01 03:50:18.339208',NULL),(24,1,'FF0761D7509116BD31E54A57B10D499C35838E43ADB88491558B46A578D353F1','2026-09-08 03:54:54.702532','2026-09-01 03:54:54.702600','2026-09-01 05:12:46.903468'),(25,1,'D2D3B0F820B7533A5991AFE57B9FFAEBEDC1ED8E833019A1AB5E5E9E7E388DEE','2026-09-08 05:12:46.916053','2026-09-01 05:12:46.916054','2026-09-01 05:15:37.267205'),(26,1,'9CEA0764D57E93706487A3599A7920D8E4E63FFA53B8186F74ACDB8B4C68D545','2026-09-08 05:15:50.359969','2026-09-01 05:15:50.359969',NULL),(27,1,'E3D94EDDDA8073D82644E5EE6184135F9783090519264BB3373FAAF65F84C4FB','2026-09-12 05:40:11.190094','2026-09-05 05:40:11.190172',NULL),(28,1,'907D0D1BBEF6DA3EC1847DC1A467E76289AAF85648360E5ED1F7B7E59B4B1AB4','2026-09-12 06:20:42.981684','2026-09-05 06:20:42.981754',NULL),(29,1,'EE38AC2C4D1EE13FB690726B8F250D133CDE0E21C30C32BE72DCF12F4938FF61','2026-09-12 06:42:41.093836','2026-09-05 06:42:41.093838',NULL),(30,1,'28FD74A49D45D3042B53807EB01D8C945005FBBE185C6003DBB0EC0C75E65CBC','2026-09-12 07:04:53.307179','2026-09-05 07:04:53.307181','2026-09-05 07:20:20.276427'),(31,1,'F07DF1014F7448255FA0AF6D716A03F989A11E77DC2EC87FCD128A6C46D5442E','2026-09-12 07:20:20.336383','2026-09-05 07:20:20.336532','2026-09-05 14:59:55.880991'),(32,1,'3FFD95AE46A07634109F2D5D300FE3919554A7816EDA099C2F6408EA21FF7341','2026-09-12 14:59:55.997429','2026-09-05 14:59:55.997661',NULL),(33,1,'2957DE2BE7CF1119180CA6A8962AD76CE60B976F81737D85561A8EE449082881','2026-09-12 18:32:05.871597','2026-09-05 18:32:05.871672','2026-09-05 18:47:05.426816'),(34,1,'FD73021684627274CFEF32CF8BF28367648253213FE092E7B32CFEAA08A2D86B','2026-09-12 18:47:05.444309','2026-09-05 18:47:05.444310','2026-09-05 18:48:43.458990'),(35,1,'B0461122D0A8FB81E602E1F4AF97DCF52CDECF6A4CFA7DF8A5D8080EAB89D6F3','2026-09-12 18:51:55.867555','2026-09-05 18:51:55.867556',NULL),(36,1,'0647315D82952DDF06A3A82EE7BD5465D62881538124779BC5E0EF14497610B1','2026-12-05 15:15:52.432502','2026-11-28 15:15:52.432628',NULL);
/*!40000 ALTER TABLE `refreshtokens` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `users`
--

DROP TABLE IF EXISTS `users`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `users` (
  `Id` int NOT NULL AUTO_INCREMENT,
  `ClientId` int NOT NULL,
  `FullName` varchar(150) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci NOT NULL,
  `MobileNumber` varchar(20) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci NOT NULL,
  `Email` varchar(150) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci DEFAULT NULL,
  `PasswordHash` longtext CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci NOT NULL,
  `Role` varchar(50) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci NOT NULL,
  `IsActive` tinyint(1) NOT NULL,
  `CreatedAt` datetime(6) NOT NULL,
  `UpdatedAt` datetime(6) DEFAULT NULL,
  PRIMARY KEY (`Id`),
  UNIQUE KEY `IX_Users_MobileNumber` (`MobileNumber`),
  KEY `IX_Users_ClientId` (`ClientId`),
  CONSTRAINT `FK_Users_Clients_ClientId` FOREIGN KEY (`ClientId`) REFERENCES `clients` (`Id`) ON DELETE RESTRICT
) ENGINE=InnoDB AUTO_INCREMENT=2 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `users`
--

LOCK TABLES `users` WRITE;
/*!40000 ALTER TABLE `users` DISABLE KEYS */;
INSERT INTO `users` VALUES (1,1,'Ishan nadaf','8530013777','ishan@gmail.com','100000.nhXix7hQ+Yd7wjL+KIItKw==.iP8MRDlBxJL3Fm1GM7/HA+v+ZpQzGfDRvvN3SOvkCGA=','Owner',1,'2026-08-24 17:48:55.505767',NULL);
/*!40000 ALTER TABLE `users` ENABLE KEYS */;
UNLOCK TABLES;
/*!40103 SET TIME_ZONE=@OLD_TIME_ZONE */;

/*!40101 SET SQL_MODE=@OLD_SQL_MODE */;
/*!40014 SET FOREIGN_KEY_CHECKS=@OLD_FOREIGN_KEY_CHECKS */;
/*!40014 SET UNIQUE_CHECKS=@OLD_UNIQUE_CHECKS */;
/*!40101 SET CHARACTER_SET_CLIENT=@OLD_CHARACTER_SET_CLIENT */;
/*!40101 SET CHARACTER_SET_RESULTS=@OLD_CHARACTER_SET_RESULTS */;
/*!40101 SET COLLATION_CONNECTION=@OLD_COLLATION_CONNECTION */;
/*!40111 SET SQL_NOTES=@OLD_SQL_NOTES */;

-- Dump completed on 2026-12-01 17:16:52
