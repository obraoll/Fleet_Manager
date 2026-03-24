-- ============================================
-- FLEET MANAGER - Script SQLite
-- Base de données SQLite (compatible standalone)
-- Version: 2.0
-- Date: 2025-11-24
-- ============================================
-- Note: SQLite ne supporte pas ENUM, utilise VARCHAR à la place
-- Note: SQLite utilise INTEGER PRIMARY KEY AUTOINCREMENT au lieu de AUTO_INCREMENT
-- Note: SQLite utilise TEXT au lieu de VARCHAR/TEXT pour certains champs

-- ============================================
-- 1. TABLE USERS (Utilisateurs)
-- ============================================
CREATE TABLE IF NOT EXISTS Users (
    UserId INTEGER PRIMARY KEY AUTOINCREMENT,
    Username VARCHAR(50) NOT NULL UNIQUE,
    PasswordHash VARCHAR(255) NOT NULL,
    FullName VARCHAR(100) NOT NULL,
    Email VARCHAR(100),
    Role VARCHAR(20) NOT NULL DEFAULT 'User',
    IsActive INTEGER NOT NULL DEFAULT 1,
    CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP,
    LastLogin DATETIME NULL,
    ImagePath VARCHAR(500)
);

CREATE INDEX IF NOT EXISTS idx_username ON Users(Username);
CREATE INDEX IF NOT EXISTS idx_role ON Users(Role);

-- Mot de passe: "Admin123!" (hashé avec BCrypt)
-- Rôles disponibles: SuperAdmin, Admin, User
INSERT OR IGNORE INTO Users (Username, PasswordHash, FullName, Email, Role, IsActive, LastLogin) VALUES
('superadmin', '$2a$11$8Z3qN5x7Y2hWJKf.3LZxY.NwF5mVZ6p8QxN3C1K8L9mB5H7J6D4Fy', 'Admin Système', 'superadmin@fleetmanager.fr', 'SuperAdmin', 1, '2025-11-24 08:00:00'),
('admin', '$2a$11$8Z3qN5x7Y2hWJKf.3LZxY.NwF5mVZ6p8QxN3C1K8L9mB5H7J6D4Fy', 'Jean Dupont', 'admin@fleetmanager.fr', 'Admin', 1, '2025-11-24 08:30:00'),
('user1', '$2a$11$8Z3qN5x7Y2hWJKf.3LZxY.NwF5mVZ6p8QxN3C1K8L9mB5H7J6D4Fy', 'Pierre Bernard', 'pierre.bernard@fleetmanager.fr', 'User', 1, '2025-11-24 09:00:00'),
('user2', '$2a$11$8Z3qN5x7Y2hWJKf.3LZxY.NwF5mVZ6p8QxN3C1K8L9mB5H7J6D4Fy', 'Sophie Dubois', 'sophie.dubois@fleetmanager.fr', 'User', 1, '2025-11-23 14:20:00'),
('user3', '$2a$11$8Z3qN5x7Y2hWJKf.3LZxY.NwF5mVZ6p8QxN3C1K8L9mB5H7J6D4Fy', 'Marie Martin', 'marie.martin@fleetmanager.fr', 'User', 1, '2025-11-23 10:15:00');

-- ============================================
-- 2. TABLE DRIVERS (Conducteurs)
-- ============================================
CREATE TABLE IF NOT EXISTS Drivers (
    DriverId INTEGER PRIMARY KEY AUTOINCREMENT,
    FirstName VARCHAR(50) NOT NULL,
    LastName VARCHAR(50) NOT NULL,
    LicenseNumber VARCHAR(20) NOT NULL UNIQUE,
    LicenseExpiryDate DATE NOT NULL,
    PhoneNumber VARCHAR(20),
    Email VARCHAR(100),
    HireDate DATE NOT NULL,
    Status VARCHAR(20) NOT NULL DEFAULT 'Actif',
    CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP
);

CREATE INDEX IF NOT EXISTS idx_license_number ON Drivers(LicenseNumber);

INSERT OR IGNORE INTO Drivers (FirstName, LastName, LicenseNumber, LicenseExpiryDate, PhoneNumber, Email, HireDate, Status) VALUES
('Thomas', 'Lefebvre', 'DL123456789', '2027-06-15', '06 12 34 56 78', 'thomas.lefebvre@email.fr', '2020-03-15', 'Actif'),
('Julie', 'Moreau', 'DL987654321', '2028-02-20', '06 23 45 67 89', 'julie.moreau@email.fr', '2019-05-10', 'Actif'),
('Marc', 'Simon', 'DL456789123', '2026-11-30', '06 34 56 78 90', 'marc.simon@email.fr', '2021-01-20', 'Actif'),
('Isabelle', 'Laurent', 'DL789123456', '2027-09-10', '06 45 67 89 01', 'isabelle.laurent@email.fr', '2018-08-05', 'Actif'),
('Nicolas', 'Michel', 'DL321654987', '2026-04-25', '06 56 78 90 12', 'nicolas.michel@email.fr', '2022-06-12', 'Actif'),
('Claire', 'Garcia', 'DL654987321', '2028-07-18', '06 67 89 01 23', 'claire.garcia@email.fr', '2020-11-30', 'Actif'),
('Philippe', 'Roux', 'DL147258369', '2027-01-05', '06 78 90 12 34', 'philippe.roux@email.fr', '2019-03-22', 'Actif'),
('Sandrine', 'Fontaine', 'DL963852741', '2026-08-14', '06 89 01 23 45', 'sandrine.fontaine@email.fr', '2021-09-15', 'Actif');

-- ============================================
-- 3. TABLE VEHICLES (Véhicules)
-- ============================================
CREATE TABLE IF NOT EXISTS Vehicles (
    VehicleId INTEGER PRIMARY KEY AUTOINCREMENT,
    RegistrationNumber VARCHAR(20) NOT NULL UNIQUE,
    Brand VARCHAR(50) NOT NULL,
    Model VARCHAR(50) NOT NULL,
    Year INTEGER NOT NULL,
    VehicleType VARCHAR(20) NOT NULL,
    FuelType VARCHAR(20) NOT NULL,
    CurrentMileage DECIMAL(10,2) NOT NULL DEFAULT 0,
    TankCapacity DECIMAL(5,2) NOT NULL DEFAULT 0,
    AverageFuelConsumption DECIMAL(5,2) NOT NULL DEFAULT 0,
    Status VARCHAR(20) NOT NULL DEFAULT 'Actif',
    PurchaseDate DATE,
    PurchasePrice DECIMAL(10,2),
    InsuranceExpiryDate DATE,
    TechnicalInspectionDate DATE,
    Notes TEXT,
    ImagePath VARCHAR(500),
    CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP
);

CREATE INDEX IF NOT EXISTS idx_status ON Vehicles(Status);
CREATE INDEX IF NOT EXISTS idx_registration ON Vehicles(RegistrationNumber);
CREATE INDEX IF NOT EXISTS idx_vehicle_type ON Vehicles(VehicleType);
CREATE INDEX IF NOT EXISTS idx_fuel_type ON Vehicles(FuelType);

INSERT OR IGNORE INTO Vehicles (RegistrationNumber, Brand, Model, Year, VehicleType, FuelType, CurrentMileage, TankCapacity, AverageFuelConsumption, Status, PurchaseDate, PurchasePrice, InsuranceExpiryDate, TechnicalInspectionDate, Notes) VALUES
('AB-123-CD', 'Renault', 'Clio V', 2022, 'Voiture', 'Essence', 45280.50, 42.00, 5.8, 'Actif', '2022-01-15', 18500.00, '2026-01-15', '2026-01-15', 'Véhicule de direction'),
('EF-456-GH', 'Peugeot', '308', 2021, 'Voiture', 'Diesel', 68420.75, 50.00, 4.9, 'Actif', '2021-03-20', 22000.00, '2026-03-20', '2025-12-10', 'Véhicule commercial'),
('IJ-789-KL', 'Citroën', 'C3', 2023, 'Voiture', 'Essence', 28150.00, 45.00, 6.2, 'Actif', '2023-05-10', 17800.00, '2027-05-10', '2027-05-10', NULL),
('MN-012-OP', 'Renault', 'Mégane', 2020, 'Voiture', 'Diesel', 95600.25, 50.00, 5.1, 'Actif', '2020-06-18', 24500.00, '2025-12-18', '2025-12-18', 'Maintenance fréquente'),
('QR-345-ST', 'Volkswagen', 'Golf', 2021, 'Voiture', 'Essence', 52340.00, 50.00, 5.5, 'Actif', '2021-09-25', 26000.00, '2026-09-25', '2026-03-15', NULL),
('UV-678-WX', 'Renault', 'Kangoo', 2022, 'Utilitaire', 'Diesel', 72500.50, 60.00, 6.8, 'Actif', '2022-02-10', 21000.00, '2026-02-10', '2026-02-10', 'Véhicule de livraison'),
('YZ-901-AB', 'Peugeot', 'Partner', 2021, 'Utilitaire', 'Diesel', 88230.00, 55.00, 6.5, 'Actif', '2021-07-15', 19500.00, '2025-12-15', '2025-12-15', NULL);

-- ============================================
-- 4. TABLE VEHICLE_ASSIGNMENTS (Affectations)
-- ============================================
CREATE TABLE IF NOT EXISTS VehicleAssignments (
    AssignmentId INTEGER PRIMARY KEY AUTOINCREMENT,
    VehicleId INTEGER NOT NULL,
    DriverId INTEGER NOT NULL,
    AssignmentDate DATE NOT NULL,
    ReturnDate DATE,
    StartMileage DECIMAL(10,2) NOT NULL,
    EndMileage DECIMAL(10,2),
    Status VARCHAR(20) NOT NULL DEFAULT 'EnCours',
    Notes TEXT,
    CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP,
    FOREIGN KEY (VehicleId) REFERENCES Vehicles(VehicleId) ON DELETE CASCADE,
    FOREIGN KEY (DriverId) REFERENCES Drivers(DriverId) ON DELETE CASCADE
);

CREATE INDEX IF NOT EXISTS idx_vehicle_assignments_vehicle ON VehicleAssignments(VehicleId);
CREATE INDEX IF NOT EXISTS idx_vehicle_assignments_driver ON VehicleAssignments(DriverId);

-- ============================================
-- 5. TABLE FUEL_RECORDS (Pleins de carburant)
-- ============================================
CREATE TABLE IF NOT EXISTS FuelRecords (
    FuelRecordId INTEGER PRIMARY KEY AUTOINCREMENT,
    VehicleId INTEGER NOT NULL,
    DriverId INTEGER,
    RefuelDate DATETIME NOT NULL,
    Mileage DECIMAL(10,2) NOT NULL,
    LitersRefueled DECIMAL(10,2) NOT NULL,
    PricePerLiter DECIMAL(5,3) NOT NULL,
    TotalCost DECIMAL(10,2) NOT NULL,
    FuelType VARCHAR(20) NOT NULL,
    Station VARCHAR(100),
    CalculatedConsumption DECIMAL(5,2),
    IsFullTank INTEGER NOT NULL DEFAULT 1,
    PaymentMethod VARCHAR(20),
    Notes TEXT,
    CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP,
    FOREIGN KEY (VehicleId) REFERENCES Vehicles(VehicleId) ON DELETE CASCADE,
    FOREIGN KEY (DriverId) REFERENCES Drivers(DriverId) ON DELETE SET NULL
);

CREATE INDEX IF NOT EXISTS idx_fuel_vehicle_date ON FuelRecords(VehicleId, RefuelDate);
CREATE INDEX IF NOT EXISTS idx_fuel_date ON FuelRecords(RefuelDate);

-- ============================================
-- 6. TABLE MAINTENANCE_RECORDS (Maintenance)
-- ============================================
CREATE TABLE IF NOT EXISTS MaintenanceRecords (
    MaintenanceId INTEGER PRIMARY KEY AUTOINCREMENT,
    VehicleId INTEGER NOT NULL,
    MaintenanceDate DATE NOT NULL,
    MaintenanceType VARCHAR(20) NOT NULL,
    Description TEXT NOT NULL,
    Mileage DECIMAL(10,2) NOT NULL,
    Cost DECIMAL(10,2) NOT NULL,
    Provider VARCHAR(100),
    NextMaintenanceDate DATE,
    NextMaintenanceMileage DECIMAL(10,2),
    InvoiceNumber VARCHAR(50),
    Notes TEXT,
    CreatedBy INTEGER,
    CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP,
    FOREIGN KEY (VehicleId) REFERENCES Vehicles(VehicleId) ON DELETE CASCADE,
    FOREIGN KEY (CreatedBy) REFERENCES Users(UserId) ON DELETE SET NULL
);

CREATE INDEX IF NOT EXISTS idx_maintenance_vehicle_date ON MaintenanceRecords(VehicleId, MaintenanceDate);
CREATE INDEX IF NOT EXISTS idx_maintenance_type ON MaintenanceRecords(MaintenanceType);

-- Activer les clés étrangères pour SQLite
PRAGMA foreign_keys = ON;

