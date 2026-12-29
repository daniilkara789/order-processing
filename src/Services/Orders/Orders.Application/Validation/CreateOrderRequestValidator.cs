using System.Collections.Generic;
using System.Linq;

using FluentValidation;

using Orders.Application.Contracts;

namespace Orders.Application.Validation
{
    public class CreateOrderRequestValidator : AbstractValidator<CreateOrderRequest>
    {
        private const int MAX_ITEMS = 50;

        public CreateOrderRequestValidator()
        {
            RuleFor(request => request.CustomerId).NotEmpty();
            RuleFor(request => request.Items)
                .Cascade(CascadeMode.Stop)
                .NotEmpty()
                .Must(items => items.Count <= MAX_ITEMS)
                .WithMessage($"Order can not contain more than {MAX_ITEMS} items.")
                .Must(HaveUniqueProducts)
                .WithMessage("Each product must appear in the order only once.");
            RuleForEach(request => request.Items)
                .NotNull()
                .SetValidator(new CreateOrderItemRequestValidator());
        }

        private static bool HaveUniqueProducts(List<CreateOrderItemRequest> items)
        {
            // Null items are reported by a separate rule
            List<CreateOrderItemRequest> existingItems = items.Where(item => item is not null).ToList();

            return existingItems.DistinctBy(item => item.ProductId).Count() == existingItems.Count;
        }
    }
}
