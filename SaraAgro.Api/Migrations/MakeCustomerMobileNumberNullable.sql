-- SaraAgro: make customer mobile number optional.
-- Safe to run when the column is already nullable.
ALTER TABLE `Customers`
    MODIFY COLUMN `MobileNumber` VARCHAR(20)
    CHARACTER SET utf8mb4
    NULL;
