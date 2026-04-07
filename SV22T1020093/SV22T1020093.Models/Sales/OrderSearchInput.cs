using SV22T1020093.Models.Common;
using System.ComponentModel.DataAnnotations;

namespace SV22T1020093.Models.Sales
{
    /// <summary>
    /// Đầu vào tìm kiếm, phân trang đơn hàng
    /// </summary>
    public class OrderSearchInput : PaginationSearchInput
    {
        /// <summary>
        /// Lọc theo khách hàng (0 = không lọc, dùng cho cửa hàng)
        /// </summary>
        public int CustomerID { get; set; }
        /// <summary>
        /// Trạng thái đơn hàng
        /// </summary>
        public OrderStatusEnum Status { get; set; }
        /// <summary>
        /// Từ ngày (ngày lập đơn hàng)
        /// </summary>
        //public DateTime? DateFrom { get; set; }
        ///// <summary>
        ///// Đến ngày (ngày lập đơn hàng)
        ///// </summary>
        //public DateTime? DateTo { get; set; }

        [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
        public DateTime? DateFrom { get; set; }

        [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
        public DateTime? DateTo { get; set; }
    }
}
