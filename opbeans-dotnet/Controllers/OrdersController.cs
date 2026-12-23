using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AutoMapper;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OpbeansDotnet.Data;
using OpbeansDotnet.Model;

namespace OpbeansDotnet.Controllers
{
	[Route("api/[controller]")]
	[ApiController]
	public class OrdersController : ControllerBase
	{
		// The seed data has over 90,000 orders; returning them all exhausts the container's memory.
		private const int MaxOrders = 1000;

		private readonly OpbeansDbContext _dbDbContext;

		public OrdersController(OpbeansDbContext dbDbContext) => _dbDbContext = dbDbContext;

		public ActionResult<IEnumerable<Order>> Get() =>
			_dbDbContext.Orders.Include(n => n.Customer).OrderBy(n => n.Id).Take(MaxOrders)
				.Select(n => Mapper.Map<Order>(n)).ToList();

		[HttpGet("{id:int?}")]
		public ActionResult<OrderDetail> Get(int id)
		{
			var order = _dbDbContext.Orders.First(n => n.Id == id);

			return _dbDbContext.OrderLines
				.Join(_dbDbContext.Products,
					line => line.ProductId,
					prod => prod.Id,
					(line, prod) => new OrderDetail
					{
						Id = order.Id, CreatedAt = order.CreatedAt, CustomerId = order.CustomerId,
						Lines = Mapper.Map<Product>(prod)
					}).First(n => n.Id == order.Id);
		}

/**
 * Example body:
 * {
 *   customer_id: 1,
 *   lines: [
 *     {id: 1, amount: 1}
 *   ]
 * }
 */
		[HttpPost]
		public ActionResult Post([FromBody] NewOrder newOrder)
		{
			var insertedOrder = _dbDbContext.Orders.Add(new Orders
			{
				CreatedAt = DateTime.UtcNow.ToString("yyyy/MM/dd HH:mm:ss.fff",
					CultureInfo.InvariantCulture),
				CustomerId = newOrder.CustomerId
			});

			foreach (var item in newOrder.Lines)
			{
				_dbDbContext.OrderLines.Add(new OrderLines
				{
					Amount = item.Amount,
					OrderId = insertedOrder.Entity.Id,
					ProductId = item.ProductId,
				});
			}

			_dbDbContext.SaveChanges();

			return Ok();
		}
	}
}
