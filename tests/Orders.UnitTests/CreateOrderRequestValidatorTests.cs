using System;
using System.Collections.Generic;

using FluentValidation.Results;

using Orders.Application.Contracts;
using Orders.Application.Validation;

using Xunit;

namespace Orders.UnitTests
{
    public class CreateOrderRequestValidatorTests
    {
        private readonly CreateOrderRequestValidator _validator = new CreateOrderRequestValidator();

        [Fact]
        public void Validate_ValidRequest_Passes()
        {
            ValidationResult result = _validator.Validate(CreateRequest(CreateItem(1), CreateItem(5)));

            Assert.True(result.IsValid);
        }

        [Fact]
        public void Validate_WithoutItems_Fails()
        {
            Assert.False(_validator.Validate(CreateRequest()).IsValid);
        }

        [Fact]
        public void Validate_WithTooManyItems_Fails()
        {
            CreateOrderItemRequest[] items = new CreateOrderItemRequest[51];
            for (int i = 0; i < items.Length; i++)
            {
                items[i] = CreateItem(1);
            }

            Assert.False(_validator.Validate(CreateRequest(items)).IsValid);
        }

        [Fact]
        public void Validate_WithDuplicateProducts_Fails()
        {
            CreateOrderItemRequest item = CreateItem(1);

            Assert.False(_validator.Validate(CreateRequest(item, item)).IsValid);
        }

        [Fact]
        public void Validate_WithNullItem_FailsWithoutException()
        {
            Assert.False(_validator.Validate(CreateRequest(null!, CreateItem(1))).IsValid);
        }

        [Fact]
        public void Validate_WithZeroQuantity_Fails()
        {
            Assert.False(_validator.Validate(CreateRequest(CreateItem(0))).IsValid);
        }

        private static CreateOrderItemRequest CreateItem(int quantity)
        {
            return new CreateOrderItemRequest { ProductId = Guid.NewGuid(), Quantity = quantity };
        }

        private static CreateOrderRequest CreateRequest(params CreateOrderItemRequest[] items)
        {
            return new CreateOrderRequest
            {
                CustomerId = Guid.NewGuid(),
                Items = new List<CreateOrderItemRequest>(items)
            };
        }
    }
}
