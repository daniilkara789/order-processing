using FluentValidation;

using Orders.Application.Contracts;
using Orders.Domain.Entities;

namespace Orders.Application.Validation
{
    public class CreateOrderItemRequestValidator : AbstractValidator<CreateOrderItemRequest>
    {
        public CreateOrderItemRequestValidator()
        {
            RuleFor(item => item.ProductId).NotEmpty();
            RuleFor(item => item.Quantity).InclusiveBetween(1, OrderItem.MAX_QUANTITY);
        }
    }
}
