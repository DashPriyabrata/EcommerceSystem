# ECommerce Solution - Docker Setup

This solution contains microservices with Kafka-based event-driven architecture.

## Services

- **Zookeeper**: Kafka coordination service
- **Kafka**: Message broker (confluentinc/cp-kafka:7.5.0)
- **UserService**: Manages users and publishes `user-created` events (Port: 5001)
- **OrderService**: Manages orders and publishes `order-created` events (Port: 5002)
- **Kafka UI**: Web UI for monitoring Kafka topics and messages (Port: 9090)

## Prerequisites

- Docker Desktop installed
- Docker Compose installed

## Getting Started

### Start all services

```bash
docker-compose up -d
```

### View logs

```bash
# All services
docker-compose logs -f

# Specific service
docker-compose logs -f userservice
docker-compose logs -f orderservice
docker-compose logs -f kafka
```

### Stop all services

```bash
docker-compose down
```

### Rebuild services

```bash
docker-compose up -d --build
```

## API Endpoints

### UserService (http://localhost:5001)

- `POST /users` - Create a new user
  ```json
  {
    "name": "John Doe",
    "email": "john@example.com"
  }
  ```
- `GET /users` - Get all users
- `GET /users/{id}` - Get user by ID
- `PUT /users/{id}` - Update user (only Name and Email can be updated)
  ```json
  {
    "name": "Updated Name",
    "email": "updated@example.com"
  }
  ```
- `TotalOrders` field - Auto-updated when orders are created (read-only, cannot be modified via API)
- Swagger UI: http://localhost:5001/swagger

### OrderService (http://localhost:5002)

- `POST /orders` - Create a new order
  ```json
  {
    "userId": "guid-here",
    "product": "Laptop",
    "quantity": 1,
    "price": 999.99
  }
  ```
- `GET /orders/{id}` - Get order by ID
- `GET /orders/user/{userId}` - Get all orders for a user
- Swagger UI: http://localhost:5002/swagger

### Kafka UI (http://localhost:9090)

- Monitor Kafka topics
- View messages in real-time
- Check consumer groups and lag

## Event Flow

1. **UserService** creates a user → publishes `UserCreatedEvent` to `user-created` topic
2. **OrderService** consumes `user-created` events → logs "New User Sync: [Name]"
3. **OrderService** creates an order → publishes `OrderCreatedEvent` to `order-created` topic
4. **UserService** consumes `order-created` events → increments user's `TotalOrders` field automatically

## Environment Variables

Both services use the following Kafka configuration:

- `Kafka__BootstrapServers=kafka:9092` (internal Docker network)
- Consumer group IDs are automatically configured

## Kafka Access

Kafka is accessible from:
- Inside Docker network: `kafka:9092`
- From host machine: `localhost:29092`

## Port Mappings

| Service | Port | URL |
|---------|------|-----|
| UserService | 5001 | http://localhost:5001 |
| OrderService | 5002 | http://localhost:5002 |
| Kafka UI | 9090 | http://localhost:9090 |
| Zookeeper | 2181 | localhost:2181 |
| Kafka (internal) | 9092 | kafka:9092 |
| Kafka (host) | 29092 | localhost:29092 |

## Troubleshooting

### Services fail to start
- Ensure Kafka is healthy before services start (configured with healthcheck)
- Check logs: `docker-compose logs kafka`

### Cannot connect to Kafka
- Verify Kafka container is running: `docker ps`
- Check Kafka logs: `docker-compose logs kafka`
- Access Kafka UI: http://localhost:9090

### Port conflicts
- If port 9090 is in use, modify docker-compose.yml: change `"9090:8080"` to another port
- If ports 5001 or 5002 are in use, modify docker-compose.yml accordingly

### Rebuild after code changes

```bash
# Rebuild all services
docker-compose up -d --build

# Or rebuild specific service
docker-compose up -d --build userservice
docker-compose up -d --build orderservice
```

## Testing the System

Run the included test script to validate the entire system:

```bash
./test-docker-setup.ps1
```

This will:
1. Start all services
2. Create a test user
3. Create a test order
4. Verify the event flow
5. Display Swagger UI links
