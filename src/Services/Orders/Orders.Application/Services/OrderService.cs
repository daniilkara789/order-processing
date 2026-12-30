using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using FluentValidation;

using Microsoft.Extensions.Logging;

using Orders.Application.Abstractions;
using Orders.Application.Contracts;
using Orders.Application.Exceptions;
using Orders.Application.Sagas;
using Orders.Domain.Entities;

namespace Orders.Application.Services
{
    public class OrderService : IOrderService
    {
        private const string CANCELLED_BY_CUSTOMER = "Cancelled by the customer.";
        private const string CANCELLED_BY_ADMIN = "Cancelled by the administrator.";

        private readonly ICurrentUser _currentUser;
        private readonly IOrderRepository _orderRepository;
        private readonly IProductRepository _productRepository;
        private readonly IOrderQueries _orderQueries;
        private readonly IOrderSagaCoordinator _sagaCoordinator;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IValidator<CreateOrderRequest> _createValidator;
        private readonly IValidator<OrderListRequest> _listValidator;
        private readonly TimeProvider _timeProvider;
        private readonly ILogger<OrderService> _logger;

        public OrderService(
            ICurrentUser currentUser,
            IOrderRepository orderRepository,
            IProductRepository productRepository,
            IOrderQueries orderQueries,
            IOrderSagaCoordinator sagaCoordinator,
            IUnitOfWork unitOfWork,
            IValidator<CreateOrderRequest> createValidator,
            IValidator<OrderListRequest> listValidator,
            TimeProvider timeProvider,
            ILogger<OrderService> logger)
        {
            _currentUser = currentUser;
            _orderRepository = orderRepository;
            _productRepository = productRepository;
            _orderQueries = orderQueries;
            _sagaCoordinator = sagaCoordinator;
            _unitOfWork = unitOfWork;
            _createValidator = createValidator;
            _listValidator = listValidator;
            _timeProvider = timeProvider;
            _logger = logger;
        }

        /// <summary>
        /// Creates an order. Prices are taken from the catalog, the client sends only products and quantities
        /// </summary>
        /// <param name="request">List of products</param>
        /// <param name="cancellationToken">Cancels the operation</param>
        public async Task<OrderResponse> CreateAsync(CreateOrderRequest request, CancellationToken cancellationToken)
        {
            await _createValidator.ValidateAndThrowAsync(request, cancellationToken);

            List<Guid> productIds = request.Items.Select(item => item.ProductId).ToList();
            List<Product> products = await _productRepository.GetActiveByIdsAsync(productIds, cancellationToken);
            Dictionary<Guid, Product> productsById = products.ToDictionary(product => product.Id);

            List<OrderItem> orderItems = new List<OrderItem>(request.Items.Count);
            for (int i = 0; i < request.Items.Count; i++)
            {
                CreateOrderItemRequest item = request.Items[i];
                if (!productsById.TryGetValue(item.ProductId, out Product? product))
                {
                    throw new NotFoundException(nameof(Product), item.ProductId);
                }

                orderItems.Add(new OrderItem(product.Id, product.Name, product.Price, item.Quantity));
            }

            Order order = Order.Create(_currentUser.Id, orderItems, _timeProvider.GetUtcNow());
            _orderRepository.Add(order);
            _sagaCoordinator.Start(order);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            _logger.LogInformation("Order {OrderId} created, total amount {TotalAmount}", order.Id, order.TotalAmount);

            return OrderResponse.FromEntity(order);
        }

        public async Task<OrderResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken)
        {
            Order order = await GetOrderAsync(id, cancellationToken);

            return OrderResponse.FromEntity(order);
        }

        public async Task<PagedResponse<OrderSummaryResponse>> GetPageAsync(OrderListRequest request, CancellationToken cancellationToken)
        {
            await _listValidator.ValidateAndThrowAsync(request, cancellationToken);

            Guid? customerId = _currentUser.IsAdmin ? request.CustomerId : _currentUser.Id;

            return await _orderQueries.GetPageAsync(request, customerId, cancellationToken);
        }

        public Task<OrderResponse> ShipAsync(Guid id, CancellationToken cancellationToken)
        {
            return ChangeStatusAsync(id, (order, changedAt) => order.Ship(changedAt), cancellationToken);
        }

        public Task<OrderResponse> CompleteAsync(Guid id, CancellationToken cancellationToken)
        {
            return ChangeStatusAsync(id, (order, changedAt) => order.Complete(changedAt), cancellationToken);
        }

        /// <summary>
        /// Cancels the order at once. The stock and the money are returned later by the saga
        /// </summary>
        /// <param name="id">Order id</param>
        /// <param name="cancellationToken">Cancels the operation</param>
        public async Task<OrderResponse> CancelAsync(Guid id, CancellationToken cancellationToken)
        {
            Order order = await GetOrderAsync(id, cancellationToken);
            string reason = order.CustomerId == _currentUser.Id ? CANCELLED_BY_CUSTOMER : CANCELLED_BY_ADMIN;
            order.Cancel(reason, _timeProvider.GetUtcNow());
            await _sagaCoordinator.CancelAsync(order, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            _logger.LogInformation("Order {OrderId} cancelled: {Reason}", order.Id, reason);

            return OrderResponse.FromEntity(order);
        }

        private async Task<OrderResponse> ChangeStatusAsync(
            Guid id,
            Action<Order, DateTimeOffset> changeStatus,
            CancellationToken cancellationToken)
        {
            Order order = await GetOrderAsync(id, cancellationToken);
            changeStatus(order, _timeProvider.GetUtcNow());
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            _logger.LogInformation("Order {OrderId} moved to status {Status}", order.Id, order.Status);

            return OrderResponse.FromEntity(order);
        }

        private async Task<Order> GetOrderAsync(Guid id, CancellationToken cancellationToken)
        {
            Order? order = await _orderRepository.GetByIdAsync(id, cancellationToken);

            // The same answer for a missing order and for someone else's order, so it is impossible to find out which ids exist
            if (order is null || (!_currentUser.IsAdmin && order.CustomerId != _currentUser.Id))
            {
                throw new NotFoundException(nameof(Order), id);
            }

            return order;
        }
    }
}
