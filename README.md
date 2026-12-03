# Warehouse Management System (WMS)

A Warehouse Management System built with **ASP.NET Core MVC and .NET 8** to manage warehouse operations, inventory, products, stock movements, and user access.

## Overview

WMS is a web-based application designed to simplify warehouse and inventory management. It provides tools to track stock quantities, manage product batches, monitor inventory movements, and transfer stock between warehouses.

## Technologies Used

- C#
- ASP.NET Core MVC (.NET 8)
- Entity Framework Core 8
- Microsoft SQL Server
- ASP.NET Core Identity
- HTML5, CSS3, Bootstrap
- JavaScript

## Main Features

- **Product Management:** Manage products and their related information.
- **Category Management:** Organize products into categories.
- **Warehouse Management:** Manage multiple warehouses.
- **Inventory Management:** Track stock quantities across warehouses.
- **Batch Management:** Manage product batches, manufacturing dates, and expiry dates.
- **Inventory Movements:** Track stock operations and movement history.
- **Warehouse Transfers:** Transfer stock between warehouses.
- **FEFO Inventory Allocation:** Prioritize batches with the earliest expiry dates.
- **User Management:** Manage users and role-based access control.
- **Search and Filtering:** Search and filter inventory records and movements.
- **Bilingual Interface:** Support for English and Arabic.
- **Concurrency Protection:** Use database transactions and SQL Server application locks to protect stock operations.
- **Duplicate Operation Protection:** Prevent duplicate inventory transactions.

## Dashboard Screenshots

The following screenshots show the WMS dashboard interface:

![Dashboard Screenshot 1](1.png)

![Dashboard Screenshot 2](2.png)

![Dashboard Screenshot 3](3.png)

![Dashboard Screenshot 4](4.png)

![Dashboard Screenshot 5](5.png)

![Dashboard Screenshot 6](6.png)

## Architecture

The solution is organized into four main projects:

| Project | Description |
|---|---|
| WMS.Web | ASP.NET Core MVC presentation layer |
| WMS.Business | Business logic and services |
| WMS.Entities | Domain entities |
| WMS.DataAccess | Database access and Entity Framework Core configuration |

## Getting Started

### Prerequisites

- Visual Studio 2022
- .NET 8 SDK
- Microsoft SQL Server

### Installation

1. Clone the repository:

   ```bash
   git clone https://github.com/bakery338/WMS.git
   ```

2. Open `WMS.sln` in Visual Studio.

3. Configure your SQL Server connection string in `WMS.Web/appsettings.json`.

4. Apply the Entity Framework Core migrations to create or update the database.

5. Build and run the `WMS.Web` project.

## Configuration

For security reasons, actual database credentials and sensitive configuration values are not included in this repository.

Use `WMS.Web/appsettings.example.json` as a reference when configuring your local environment.

## Project Status

This project is under active development.

## Author

**Abobaker Alsdeeg Mohamed Salim**

GitHub: [bakery338](https://github.com/bakery338)
