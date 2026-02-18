    # Shinsei Traceability System API

A robust RESTful API built with **.NET 8** for managing traceability systems, including modules for Users, Customers, Racks, Suppliers, Lines, Machines, Makers, and Models. Designed using **Clean Architecture** principles.

## 🚀 Tech Stack

- **Framework**: [.NET 8](https://dotnet.microsoft.com/en-us/download/dotnet/8.0)
- **Database**: [MySQL](https://www.mysql.com/)
- **ORM**: [Entity Framework Core](https://learn.microsoft.com/en-us/ef/core/)
- **Authentication**: JWT (JSON Web Tokens)
- **Documentation**: [Swagger / OpenAPI](https://swagger.io/)
- **Testing**: [xUnit](https://xunit.net/)
- **Mapping**: [Mapster](https://github.com/MapsterMapper/Mapster)

## ✨ Features

- **Authentication & Authorization**: Secure login with JWT, role-based access control (RBAC).
- **Master Data Management**: Full CRUD operations for:
  - Users & Roles
  - Customers
  - Suppliers
  - Racks
  - Lines
  - Machines
  - Makers
  - Models
- **Advanced Querying**: Pagination, Sorting, and Filtering support for all list endpoints.
- **Validation**: Fluent validation for request data.
- **Error Handling**: Global exception handling middleware with standardized API responses.

## 🛠️ Prerequisites

Ensure you have the following installed:

- [.NET 8 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/8.0)
- [MySQL Server](https://dev.mysql.com/downloads/mysql/) (v8.0+)
- [Git](https://git-scm.com/)

## ⚙️ Installation

1.  **Clone the repository**

    ```bash
    git clone https://github.com/agungkusaeri9/shinsei-traceability-backend.git
    cd shinsei-traceability-backend
    ```

2.  **Configure Database**

    Update the `ConnectionStrings` in `ShinseiTraceabilitySystemApi.WebApi/appsettings.json` (or `appsettings.Development.json`):

    ```json
    "ConnectionStrings": {
      "DefaultConnection": "Server=localhost;Database=shinsei_traceability_db;User=root;Password=your_password;"
    },
    "Jwt": {
      "Key": "YourSuperSecretKeyHere_MustBeAtLeast32BytesLong",
      "Issuer": "ShinseiTraceabilitySystemApi",
      "Audience": "ShinseiTraceabilitySystemApiUser"
    }
    ```

3.  **Restore Dependencies**

    ```bash
    dotnet restore
    ```

4.  **Apply Migrations**

    Create the database and apply the schema:

    ```bash
    dotnet ef database update --project ShinseiTraceabilitySystemApi.Infrastructure --startup-project ShinseiTraceabilitySystemApi.WebApi
    ```

## 🏃‍♂️ Running the Application

Start the Web API project:

```bash
dotnet run --project ShinseiTraceabilitySystemApi.WebApi
```

The API will be available at:

- **HTTPS**: `https://localhost:7194` (default)
- **HTTP**: `http://localhost:5249` (default)

## 📖 API Documentation

Once the application is running, you can access the interactive Swagger documentation at:

```
https://localhost:7194/swagger
```

## 🧪 Running Tests

Execute the unit tests to ensure everything is working correctly:

```bash
dotnet test
```

## 📂 Project Structure

The solution follows **Clean Architecture**:

- **Core**
  - `Domain`: Entities, Enums, Value Objects (No dependencies).
  - `Application`: Interfaces, DTOs, Services, Validators (Depends on Domain).
- **Infrastructure**
  - `Infrastructure`: DbContext, Repositories, External Services (Depends on Application).
- **Presentation**
  - `WebApi`: Controllers, Middlewares, Program.cs (Depends on Application & Infrastructure).

## 🤝 Contributing

1.  Fork the repository.
2.  Create a feature branch (`git checkout -b feature/amazing-feature`).
3.  Commit your changes (`git commit -m 'feat: add amazing feature'`).
4.  Push to the branch (`git push origin feature/amazing-feature`).
5.  Open a Pull Request.

## 📄 License

This project is licensed under the MIT License.
