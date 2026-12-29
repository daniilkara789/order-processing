using FluentValidation;

using Orders.Application.Contracts;

namespace Orders.Application.Validation
{
    public class OrderListRequestValidator : AbstractValidator<OrderListRequest>
    {
        private const int MAX_PAGE = 100000;
        private const int MAX_PAGE_SIZE = 100;

        public OrderListRequestValidator()
        {
            RuleFor(request => request.Page).InclusiveBetween(1, MAX_PAGE);
            RuleFor(request => request.PageSize).InclusiveBetween(1, MAX_PAGE_SIZE);
            RuleFor(request => request.Status).IsInEnum();
        }
    }
}
