# PowerShell script to test the ECommerce Solution

Write-Host "Starting ECommerce Solution..." -ForegroundColor Green
docker-compose up -d

Write-Host "`nWaiting for services to be ready..." -ForegroundColor Yellow
Start-Sleep -Seconds 15

Write-Host "`n=== Testing UserService ===" -ForegroundColor Cyan

# Create a user
$userBody = @{
    name = "John Doe"
    email = "john.doe@example.com"
} | ConvertTo-Json

Write-Host "Creating user..." -ForegroundColor Yellow
$userResponse = Invoke-RestMethod -Uri "http://localhost:5001/users" -Method Post -Body $userBody -ContentType "application/json"
Write-Host "User created with ID: $($userResponse.id)" -ForegroundColor Green
$userId = $userResponse.id

Start-Sleep -Seconds 2

# Get the user to verify TotalOrders is initialized
Write-Host "`nRetrieving user details..." -ForegroundColor Yellow
$userDetails = Invoke-RestMethod -Uri "http://localhost:5001/users/$userId" -Method Get
Write-Host "User: $($userDetails.name) - Email: $($userDetails.email) - TotalOrders: $($userDetails.totalOrders)" -ForegroundColor Green

Start-Sleep -Seconds 2

Write-Host "`n=== Testing OrderService ===" -ForegroundColor Cyan

# Create an order
$orderBody = @{
    userId = $userId
    product = "Laptop"
    quantity = 2
    price = 1299.99
} | ConvertTo-Json

Write-Host "Creating order..." -ForegroundColor Yellow
$orderResponse = Invoke-RestMethod -Uri "http://localhost:5002/orders" -Method Post -Body $orderBody -ContentType "application/json"
Write-Host "Order created with ID: $($orderResponse.id)" -ForegroundColor Green
$orderId = $orderResponse.id

Start-Sleep -Seconds 2

# Get the order
Write-Host "`nRetrieving order..." -ForegroundColor Yellow
$order = Invoke-RestMethod -Uri "http://localhost:5002/orders/$orderId" -Method Get
Write-Host "Order retrieved: $($order.product) - Quantity: $($order.quantity) - Price: $($order.price)" -ForegroundColor Green

Start-Sleep -Seconds 2

# Get all orders for the user
Write-Host "`nRetrieving all orders for user..." -ForegroundColor Yellow
$userOrders = Invoke-RestMethod -Uri "http://localhost:5002/orders/user/$userId" -Method Get
Write-Host "Found $($userOrders.Count) order(s) for user" -ForegroundColor Green

Start-Sleep -Seconds 2

# Verify TotalOrders was updated
Write-Host "`nVerifying TotalOrders was updated..." -ForegroundColor Yellow
$updatedUser = Invoke-RestMethod -Uri "http://localhost:5001/users/$userId" -Method Get
Write-Host "Updated User TotalOrders: $($updatedUser.totalOrders)" -ForegroundColor Green

# Test PUT endpoint
Write-Host "`n=== Testing User Update ===" -ForegroundColor Cyan
$updateBody = @{
    name = "Jane Doe"
    email = "jane.doe@example.com"
} | ConvertTo-Json

Write-Host "Updating user..." -ForegroundColor Yellow
$updatedUserResponse = Invoke-RestMethod -Uri "http://localhost:5001/users/$userId" -Method Put -Body $updateBody -ContentType "application/json"
Write-Host "User updated: $($updatedUserResponse.name) - Email: $($updatedUserResponse.email) - TotalOrders: $($updatedUserResponse.totalOrders)" -ForegroundColor Green

Write-Host "`n=== Event Flow Verification ===" -ForegroundColor Cyan
Write-Host "UserService should show: [order-created] event in logs" -ForegroundColor Yellow
Write-Host "OrderService should show: New User Sync: John Doe in logs" -ForegroundColor Yellow

Write-Host "`nTo check logs, run:" -ForegroundColor White
Write-Host "  docker-compose logs userservice" -ForegroundColor Cyan
Write-Host "  docker-compose logs orderservice" -ForegroundColor Cyan

Write-Host "`n=== Test Complete ===" -ForegroundColor Green
Write-Host "Available endpoints:" -ForegroundColor White
Write-Host "  UserService Swagger:  http://localhost:5001/swagger" -ForegroundColor Cyan
Write-Host "  OrderService Swagger: http://localhost:5002/swagger" -ForegroundColor Cyan
Write-Host "  Kafka UI:             http://localhost:9090" -ForegroundColor Cyan
