# ChatApp - .Net Challenge

A production-ready chat application with stock quote bot functionality, built with .NET 8 on the backend and React on the frontend.

## Architecture Overview

This application follows **Clean Architecture** (Hexagonal Architecture) principles with clear separation of concerns:

- **Domain Layer**: Core business entities and interfaces
- **Application Layer**: Use cases, DTOs, and business logic
- **Infrastructure Layer**: Data access, external services, messaging
- **API Layer**: Controllers, middleware, and API configuration

## Configuration

### Backend Configuration

Key settings in `appsettings.json`:

- `ConnectionStrings`: Database and RabbitMQ connections
- `Jwt`: JWT token configuration
- `Cors`: Allowed origins for CORS
- `Serilog`: Logging configuration

### Frontend Configuration

Environment variables (`.env`):

- `VITE_API_URL`: Backend API URL (default: `http://localhost:5000/api`)

### Environment Variables

This project requires all sensitive configurations to be provided through environment variables. In production, **do not** use default or hardcoded values.

#### Required Variables

**Connection Strings:**

- `ConnectionStrings__DefaultConnection`: PostgreSQL connection string
  - Format: `Host=hostname;Database=database;Username=user;Password=password`
  - Example: `Host=localhost;Database=chatapp;Username=postgres;Password=postgres`

- `ConnectionStrings__RabbitMQ`: RabbitMQ connection string
  - Format: `amqp://user:password@host:port/`
  - Example: `amqp://guest:guest@localhost:5672/`

**JWT Configuration:**

- `Jwt__Secret`: Secret key for JWT token signing (minimum 32 characters)
  - **IMPORTANT**: Use a strong and unique key in production
  - Example: `YourSuperSecretKeyThatShouldBeAtLeast32CharactersLong!ChangeThisInProduction!`

- `Jwt__Issuer`: JWT token issuer
  - Example: `ChatApp`

- `Jwt__Audience`: JWT token audience
  - Example: `ChatApp`

#### Optional Variables

- `ASPNETCORE_ENVIRONMENT`: Execution environment (Development, Production, Testing)
- `SkipRabbitMQ`: If set to "true", disables RabbitMQ (useful for testing)
- `SkipHealthChecks`: If set to "true", disables health checks
- `SkipHostedServices`: If set to "true", disables background services
- `SkipDatabaseMigration`: If set to "true", skips automatic migrations
- `SkipFileLogging`: If set to "true", disables file logging

#### Development Configuration

In development, default values are used if variables are not defined. **Never use this in production!**

#### Production Configuration

In production, all required variables must be defined. The application will throw an exception if any are missing.

**Docker Compose:**

The `docker-compose.yml` file is already configured to use environment variables. Make sure to define secure values before running in production.

**Kubernetes / Docker Swarm:**

Use secrets or config maps to manage these variables securely.

#### Configuration Example

```bash
export ConnectionStrings__DefaultConnection="Host=db.example.com;Database=chatapp;Username=appuser;Password=securepassword"
export ConnectionStrings__RabbitMQ="amqp://appuser:securepassword@rabbitmq.example.com:5672/"
export Jwt__Secret="YourVerySecureSecretKeyAtLeast32CharactersLong12345678901234567890"
export Jwt__Issuer="ChatApp"
export Jwt__Audience="ChatApp"
export ASPNETCORE_ENVIRONMENT="Production"
```

## Quick Start with Docker

1. **Clone and navigate to the project directory**

2. **Start all services with Docker Compose:**

   ```bash
   docker-compose up -d
   ```

   This will start:

   - PostgreSQL on port 5432
   - RabbitMQ on port 5672 (Management UI on 15672)
   - Backend API on port 5000
   - Frontend on port 3000

3. **Access the application:**
   - Frontend: http://localhost:3000
   - Backend API: http://localhost:5000
   - Swagger UI: http://localhost:5000/swagger
   - RabbitMQ Management: http://localhost:15672 (guest/guest)

## Manual Setup (Without Docker)

### Backend Setup

1. **Create PostgreSQL database:**

   ```sql
   CREATE DATABASE chatapp;
   ```

2. **Update connection strings in `ChatApp.Api/appsettings.json`:**

   ```json
   {
     "ConnectionStrings": {
       "DefaultConnection": "Host=localhost;Database=chatapp;Username=your_user;Password=your_password",
       "RabbitMQ": "amqp://guest:guest@localhost:5672/"
     }
   }
   ```

3. **Restore dependencies and run migrations:**

   ```bash
   dotnet restore
   cd ChatApp.Api
   dotnet ef database update
   ```

4. **Run the backend:**

   ```bash
   dotnet run --project ChatApp.Api
   ```

   Backend will be available at `http://localhost:5000`

### Frontend Setup

1. **Navigate to frontend directory:**

   ```bash
   cd frontend
   ```

2. **Install dependencies:**

   ```bash
   npm install
   ```

3. **Configure API URL (if different from default):**
   Create `.env` file:

   ```
   VITE_API_URL=http://localhost:5000/api
   ```

4. **Start development server:**

   ```bash
   npm run dev
   ```

   Frontend will be available at `http://localhost:5173`

## Testing

Run all tests:

```bash
dotnet test
```

Run specific test project:

```bash
dotnet test ChatApp.Tests
```

## Features

### User Authentication

- Used .Net Identity
- User registration with validation
- JWT-based authentication
- Secure password hashing (SHA256)

### Chat Functionality

- Real-time message display (polling every 2 seconds)
- Last 50 messages shown
- Messages sorted by timestamp
- User identification in messages

### Stock Bot Commands

- Command format: `/stock=CODE` (e.g., `/stock=msft.us`)
- Commands are NOT stored in database
- Bot fetches stock data from Stooq API
- Bot posts formatted response as a message
- Error handling for:
  - Invalid stock codes
  - Network failures
  - Missing data

### Observability

- Structured logging with Serilog
- Health checks for database and RabbitMQ
- Request logging middleware

## API Endpoints

### Authentication

- `POST /api/auth/register` - Register new user
- `POST /api/auth/login` - Login user

### Messages

- `GET /api/messages` - Get last 50 messages (requires authentication)
- `POST /api/messages` - Send message (requires authentication)

### Rooms

- `GET /api/rooms` - Get all rooms (requires authentication)
- `GET /api/rooms/{id}` - Get room by ID (requires authentication)
- `POST /api/rooms` - Create a new room (requires authentication)

### Health

- `GET /health` - Health check endpoint

## Project Structure

```
.
├── ChatApp.Domain/          # Domain entities and interfaces
├── ChatApp.Application/     # Use cases, DTOs, handlers
├── ChatApp.Infrastructure/  # Data access, external services
├── ChatApp.Api/             # API controllers and configuration
├── ChatApp.Tests/           # Unit and integration tests
├── frontend/                # React + TypeScript frontend
├── docker-compose.yml       # Docker services configuration
└── README.md                # This file
```

## Technology Stack

- **.NET 8** - Latest LTS version
- **Entity Framework Core** - ORM
- **PostgreSQL** - Database
- **RabbitMQ** - Message queue
- **MediatR** - CQRS pattern
- **FluentValidation** - Input validation
- **Serilog** - Structured logging
- **xUnit** - Testing framework

## Security Considerations

- Passwords are hashed using SHA256 (consider upgrading to bcrypt/Argon2 in production)
- JWT tokens with expiration
- CORS configured for specific origins
- Input validation on all endpoints
- SQL injection protection via EF Core parameterized queries
