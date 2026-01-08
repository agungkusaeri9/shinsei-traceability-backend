using Microsoft.AspNetCore.Mvc;
using ShinseiTraceabilitySystemApi.Application.Common;

namespace ShinseiTraceabilitySystemApi.WebApi.Helpers
{
    public class ResponseFormatter
    {
        public static ObjectResult Success(object? data, string message = "Success", int code = 200)
        {
            var result = new ApiResponse<object>(true, message, data);
            return new ObjectResult(result) { StatusCode = code };
        }

        public static IActionResult SuccessWithPagination<T>(PaginatedList<T> paginatedList, string message = "Success", int statusCode = 200)
        {
            var response = new
            {
                status = true,
                message,
                data = paginatedList.Items,
                pagination = new
                {
                    page = paginatedList.Page,
                    limit = paginatedList.Limit,
                    totalPages = paginatedList.TotalPages,
                    total = paginatedList.Total,
                    hasPreviousPage = paginatedList.HasPreviousPage,
                    hasNextPage = paginatedList.HasNextPage
                }
            };

            return new ObjectResult(response) { StatusCode = statusCode };
        }

        public static ObjectResult Error(string message = "Error", int code = 400)
        {
            var result = new ApiResponse<string>(false, message, null);
            return new ObjectResult(result) { StatusCode = code }; ;
        }

    }
}
