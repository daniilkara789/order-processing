using Inventory.Api.Persistence;

namespace OrderFlow.IntegrationTests
{
    public class InventoryFixture : SingleServiceFixture<Inventory.Api.Program, InventoryDbContext>
    {
        public InventoryFixture()
            : base("inventory", "InventoryDb")
        {
        }
    }
}
