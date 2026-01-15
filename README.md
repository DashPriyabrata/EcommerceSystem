# ECommerce Solution - Event-Driven Microservices

A microservices-based e-commerce system demonstrating event-driven architecture focused on TDD using .NET 8, Apache Kafka, and Docker. The solution consists of two independent services (UserService and OrderService) that communicate asynchronously through Kafka message broker.

## Table of Contents
- [Project Overview](#project-overview)
- [Architecture](#architecture)
- [Technologies Used](#technologies-used)
- [Getting Started](#getting-started)
- [Testing Instructions](#testing-instructions)
- [API Documentation](#api-documentation)
- [Event Flow](#event-flow)
- [Assumptions](#assumptions)
- [Future Enhancements](#future-enhancements)
- [AI Assistant](#ai-assistant)

## Project Overview

This solution demonstrates a practical implementation of microservices architecture with the following key features:

### Core Features
- **UserService**: Manages user accounts and tracks order statistics
- **OrderService**: Manages customer orders and order history
- **Event-Driven Communication**: Services communicate via Kafka events (user-created, order-created)
- **Data Consistency**: Eventual consistency through event consumption
- **Auto-calculated Fields**: User's TotalOrders field automatically updates when orders are created
- **Field-level Update Control**: Using `[Editable(false)]` annotations to protect sensitive fields

### Key Highlights
- **Microservices Pattern**: Each service has its own database (In-Memory for demo)
- **Loose Coupling**: Services are independent and communicate only through events
- **Scalability**: Each service can be scaled independently
- **Observability**: Kafka UI for real-time monitoring of message flow
- **Containerization**: Fully Dockerized for easy deployment and portability

## Architecture

```
┌─────────────────┐         ┌─────────────────┐
│  UserService    │         │  OrderService   │
│  (Port: 5001)   │         │  (Port: 5002)   │
│                 │         │                 │
│  - Create User  │         │  - Create Order │
│  - Update User  │         │  - Get Orders   │
│  - Get Users    │         │  - Get by User  │
│                 │         │                 │
└────────┬────────┘         └────────┬────────┘
         │                           │
         │  Publishes                │  Publishes
         │  UserCreatedEvent         │  OrderCreatedEvent
         │                           │
         └──────────┐       ┌────────┘
                    │       │
              ┌─────▼───────▼─────┐
              │   Apache Kafka    │
              │   (Port: 29092)   │
              │                   │
              │  Topics:          │
              │  - user-created   │
              │  - order-created  │
              └───────────────────┘
                       │
                       │
              ┌────────▼────────┐
              │   Kafka UI      │
              │  (Port: 9090)   │
              │  Monitoring     │
              └─────────────────┘
```

### Service Communication
1. **UserService** creates a user → Publishes `UserCreatedEvent`
2. **OrderService** consumes the event → Logs new user synchronization
3. **OrderService** creates an order → Publishes `OrderCreatedEvent`
4. **UserService** consumes the event → Increments user's `TotalOrders` field

## Technologies Used

- **.NET 8** - Latest LTS version of .NET
- **ASP.NET Core Web API** - RESTful API framework
- **Entity Framework Core** - ORM with In-Memory database
- **Apache Kafka** - Message broker for event streaming
- **Confluent.Kafka** - .NET client for Kafka
- **Docker & Docker Compose** - Containerization and orchestration
- **Zookeeper** - Kafka cluster coordination
- **Kafka UI** - Web-based Kafka monitoring tool
- **Swagger/OpenAPI** - API documentation

## Getting Started

### Prerequisites
- Docker Desktop (Windows/Mac/Linux)
- Docker Compose
- PowerShell (for test script)

### Quick Start

1. **Clone the repository**
   ```bash
   git clone <repository-url>
   cd EcommerceSystem
   ```

2. **Start all services**
   ```bash
   docker-compose up -d
   ```

3. **Wait for services to be ready** (15-20 seconds)
   ```bash
   docker-compose ps
   ```

4. **Access the services**
   - UserService Swagger: http://localhost:5001/swagger
   - OrderService Swagger: http://localhost:5002/swagger
   - Kafka UI: http://localhost:9090

### Stopping Services
```bash
docker-compose down
```

### Rebuilding After Code Changes
```bash
docker-compose up -d --build
```

## Testing Instructions

### Automated Testing
Run the included PowerShell test script to validate the entire system:

```powershell
.\test-docker-setup.ps1
```

This script will:
1. Start all Docker containers
2. Create a test user
3. Verify initial TotalOrders is 0
4. Create an order for that user
5. Verify TotalOrders was incremented to 1
6. Test the user update endpoint
7. Display all endpoint URLs

### Manual Testing

Follow these steps using Swagger UI to test the complete workflow:

#### 1. Create a User

1. Open UserService Swagger UI: http://localhost:5001/swagger
2. Expand the **POST /users** endpoint
3. Click **"Try it out"**
4. Enter the request body:
   ```json
   {
     "name": "John Dash",
     "email": "john@example.com"
   }
   ```
5. Click **"Execute"**
6. **Copy the `id` from the response** (you'll need it for subsequent steps)

**Expected Response:**
```json
{
  "id": <Random-GUID>,
  "name": "John Dash",
  "email": "john@example.com",
  "totalOrders": 0
}
```

#### 2. Verify User Creation

1. In UserService Swagger, expand **GET /users**
2. Click **"Try it out"**
3. Click **"Execute"**
4. Verify `totalOrders` is **0**

#### 3. Create an Order

1. Open OrderService Swagger UI: http://localhost:5002/swagger
2. Expand the **POST /orders** endpoint
3. Click **"Try it out"**
4. Enter the request body (use the user ID from step 1):
   ```json
   {
     "userId": <User ID from step 1>,
     "product": "Laptop",
     "quantity": 1,
     "price": 1999
   }
   ```
5. Click **"Execute"**
6. **Copy the order `id` from the response**

**Expected Response:**
```json
{
  "id": <Random-GUID>,
  "userId": <User-GUID you used>,
  "product": "Laptop",
  "quantity": 1,
  "price": 1999
}
```

#### 4. Verify TotalOrders Updated (Event-Driven Logic! ✨)

1. Wait **2-3 seconds** for Kafka event to be consumed
2. Go back to UserService Swagger: http://localhost:5001/swagger
3. Use **GET /users/id** with the same user ID
4. Click **"Execute"**
5. **Verify `totalOrders` is now 1** (automatically incremented!)

**Expected Result:** The `totalOrders` field should have increased from 0 to 1, demonstrating successful event consumption.

#### 5. Get All Orders for User

1. In OrderService Swagger, expand **GET /orders/user/{userId}**
2. Click **"Try it out"**
3. Enter the user ID
4. Click **"Execute"**
5. Verify the list contains the order created in step 3

#### 6. Update User Information

1. In UserService Swagger, expand **PUT /users/{id}**
2. Click **"Try it out"**
3. Enter the user ID
4. Enter the request body:
   ```json
   {
     "name": "Jane Dash",
     "email": "jane.dash@example.com"
   }
   ```
5. Click **"Execute"**
6. Verify the response shows updated name and email
7. **Important:** Notice that `totalOrders` remains **1** (protected field cannot be modified)

#### 7. Get All Users

1. In UserService Swagger, expand **GET /users**
2. Click **"Try it out"**
3. Click **"Execute"**
4. Verify all created users are listed

#### 8. Get Order by ID

1. In OrderService Swagger, expand **GET /orders/{id}**
2. Click **"Try it out"**
3. Enter the order ID from step 3
4. Click **"Execute"**
5. Verify the order details are returned

### Monitoring Events

**View Kafka Topics and Messages:**
1. Open http://localhost:9090
2. Navigate to "Topics"
3. Select `user-created` or `order-created`
4. View messages in real-time


## API Documentation

### UserService API (Port 5001)

| Method | Endpoint | Description | Protected Fields |
|--------|----------|-------------|------------------|
| POST | /users | Create a new user | - |
| GET | /users | Get all users | - |
| GET | /users/id | Get user by ID | - |
| PUT | /users/id | Update user | Id, TotalOrders |

### OrderService API (Port 5002)

| Method | Endpoint | Description |
|--------|----------|-------------|
| POST | /orders | Create a new order |
| GET | /orders/id | Get order by ID |
| GET | /orders/user/userId | Get all orders for a user |

For detailed API schemas, refer to Swagger UI at:
- http://localhost:5001/swagger
- http://localhost:5002/swagger

## Event Flow

### Event: UserCreatedEvent
**Published by:** UserService  
**Consumed by:** OrderService  
**Topic:** `user-created`  
**Payload:**
```json
{
  "id": "guid",
  "name": "string",
  "email": "string"
}
```

### Event: OrderCreatedEvent
**Published by:** OrderService  
**Consumed by:** UserService  
**Topic:** `order-created`  
**Payload:**
```json
{
  "id": "guid",
  "userId": "guid",
  "product": "string",
  "quantity": 0,
  "price": 0.0
}
```

## Assumptions

### Technical Assumptions
1. **In-Memory Database**: Using EF Core In-Memory database for simplicity. Production should use persistent storage (SQL Server, PostgreSQL, etc.)
2. **Single Kafka Broker**: Running a single Kafka instance. Production should use a clustered setup with replication
3. **No Authentication/Authorization**: Focus is on architecture. Production needs OAuth2/JWT implementation
4. **No Data Validation**: Minimal validation implemented. Production needs comprehensive validation
5. **Synchronous Event Processing**: Events processed immediately. Production may need retry policies
6. **No Idempotency**: Event consumers don't check for duplicate processing. Production needs idempotency keys
7. **No Transactions**: No distributed transactions or saga pattern. Suitable for this scope but not for complex workflows

### Business Assumptions
1. **User Email Uniqueness**: Email addresses must be unique across all users
2. **Order Immutability**: Orders cannot be updated or deleted once created (append-only)
3. **TotalOrders Calculation**: Counts all orders regardless of status (no order cancellation logic)
4. **No Inventory Management**: Orders can be created without checking product availability

### Operational Assumptions
1. **Development Environment**: Configured for local development and testing
2. **Port Availability**: Assumes ports 5001, 5002, 9090, 2181, 9092, 29092 are available
3. **Docker Resources**: Assumes sufficient Docker resources (2GB+ RAM recommended)
4. **Network Isolation**: All services communicate through Docker bridge network

## Future Enhancements

### In Scope but Not Implemented (Due to Time/Assignment Constraints)

#### 1. Data Persistence
- Replace In-Memory databases with SQL Server/PostgreSQL
- Implement database migrations
- Add connection string configuration

#### 2. Event Reliability
- Implement retry policies for failed event consumption
- Add dead-letter queues for poison messages
- Implement event sourcing for audit trail
- Add idempotency checks to prevent duplicate processing

#### 3. API Enhancements
- Add pagination for GET all endpoints
- Implement filtering and sorting
- Add search capabilities
- Rate limiting
- API versioning (v1, v2)
- HATEOAS links in responses

#### 4. Security
- JWT-based authentication
- Role-based authorization (Admin, Customer)
- Input sanitization and validation
- HTTPS/TLS encryption
- Secrets management (Azure Key Vault, AWS Secrets Manager)

#### 5. Observability & Monitoring
- Structured logging
- Metrics collection (Prometheus)
- Health checks endpoint
- Centralized logging (ELK Stack)

#### 6. Testing
- Integration tests
- End-to-end tests
- Performance testing
- Load testing

#### 8. DevOps & CI/CD
- GitHub Actions / Azure DevOps pipelines
- Automated testing in CI
- Docker image optimization (multi-stage builds)
- Kubernetes deployment manifests
- Infrastructure as Code (Terraform)

#### 10. Additional Microservices
- **PaymentService**: Handle payment processing
- **NotificationService**: Send emails/SMS on events
- **InventoryService**: Manage product stock
- **ShippingService**: Track order fulfillment
- **API Gateway**: Single entry point (Ocelot, YARP)

### Nice to Have (Beyond Current Scope)

- Multi-region deployment
- Blue-green deployments
- A/B testing infrastructure

## Project Structure

```
EcommerceSolution/
├── src/
│   ├── OrderService/
│   │   ├── Controllers/          # API endpoints
│   │   ├── Data/                 # DbContext
│   │   ├── Kafka/                # Kafka producer
│   │   ├── Models/               # Domain models
│   │   ├── Services/             # Background consumers
│   │   ├── Dockerfile            # Container definition
│   │   └── Program.cs            # Entry point
│   │
│   ├── UserService/
│   │   ├── Controllers/          # API endpoints
│   │   ├── Data/                 # DbContext
│   │   ├── Kafka/                # Kafka producer
│   │   ├── Models/               # Domain models
│   │   ├── Services/             # Background consumers
│   │   ├── Dockerfile            # Container definition
│   │   └── Program.cs            # Entry point
│   │
│   └── Shared.Events/
│       ├── EventManager.cs       # Shared event definitions
│       └── Shared.Events.csproj
│
├── docker-compose.yml            # Service orchestration
├── Docker-README.md              # Docker-specific documentation
├── test-docker-setup.ps1         # Automated test script
├── EcommerceSolution.sln         # Visual Studio solution
└── README.md                     # This file
```

## AI Assistant
Following are some of the prompts used for coding help (coding assistant) from AI models using GitHub Copilot:

```
Create a .NET 8 Web API named UserService:
Use EF Core with an In-Memory database to manage a User entity (Id, Name, Email, TotalOrders).
Implement a POST /users endpoint that saves a user and publishes a UserCreatedEvent to a Kafka topic named 'user-created'.
Use the Confluent.Kafka NuGet package.
Create a BackgroundService (IHostedService) that consumes 'order-created' events from Kafka and logs them to the console.
Use Dependency Injection for the Kafka Producer configuration.
```
```
Write an integration test for the UserService POST /users endpoint using WebApplicationFactory. The test should:
Send a POST request with a valid JSON body.
Assert that the response is 201 Created.
Verify that the User was actually saved to the In-Memory database.
Use a Mock for the IKafkaProducer so we don't need a real Kafka broker running during unit tests.
```

#### Note:
While AI assistance was used for code generation, all code was reviewed, tested, and refined manually to ensure quality and correctness.

**Built with ❤️ using .NET 8, Kafka, and Docker**
