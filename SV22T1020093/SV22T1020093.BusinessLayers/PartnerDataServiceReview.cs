using SV22T1020093.DataLayers.Interfaces;
using SV22T1020093.DataLayers.SQLServer;
using SV22T1020093.Models.Common;
using SV22T1020093.Models.Partner;
using System.Threading.Tasks;

namespace SV22T1020093.BusinessLayers
{
    /// <summary>
    /// Cung cấp các tính năng xử lý dữ liệu liên quan đến các đối tác của hệ thống.
    /// Bao gồm:
    /// - Supplier: Nhà cung cấp
    /// - Shipper: Người giao hàng
    /// - Customer: Khách hàng
    /// 
    /// Lớp này đóng vai trò trung gian giữa Controller và DataLayer,
    /// thực hiện các thao tác xử lý dữ liệu trước khi truy xuất CSDL.
    /// </summary>
    public static class PartnerDataServiceReview
    {
        /// <summary>
        /// Đối tượng xử lý dữ liệu của nhà cung cấp
        /// </summary>
        private static readonly IGenericRepository<Supplier> supplierDB;

        /// <summary>
        /// Đối tượng xử lý dữ liệu của người giao hàng
        /// </summary>
        private static readonly IGenericRepository<Shipper> shipperDB;

        /// <summary>
        /// Đối tượng xử lý dữ liệu của khách hàng
        /// </summary>
        private static readonly ICustomerRepository customerDB;

        /// <summary>
        /// Hàm khởi tạo tĩnh.
        /// Khởi tạo các repository tương ứng để truy xuất dữ liệu từ SQL Server.
        /// </summary>
        static PartnerDataServiceReview()
        {
            supplierDB = new SupplierRepository(Configuration.ConnectionString);
            shipperDB = new ShipperRepository(Configuration.ConnectionString);
            customerDB = new CustomerRepository(Configuration.ConnectionString);
        }

        //============================================================
        //== CÁC CHỨC NĂNG LIÊN QUAN ĐẾN NHÀ CUNG CẤP (SUPPLIER) ==
        //============================================================

        /// <summary>
        /// Tìm kiếm và lấy danh sách nhà cung cấp theo dạng phân trang
        /// </summary>
        public static async Task<PagedResult<Supplier>> ListSupplierAsync(PaginationSearchInput input)
        {
            return await supplierDB.ListAsync(input);
        }

        /// <summary>
        /// Lấy thông tin chi tiết của một nhà cung cấp theo mã
        /// </summary>
        public static async Task<Supplier?> GetSupplierAsync(int supplierID)
        {
            return await supplierDB.GetAsync(supplierID);
        }

        /// <summary>
        /// Bổ sung một nhà cung cấp mới vào hệ thống
        /// </summary>
        public static async Task<int> AddSupplierAsync(Supplier supplier)
        {
            // TODO: Kiểm tra tính hợp lệ của dữ liệu
            return await supplierDB.AddAsync(supplier);
        }

        /// <summary>
        /// Cập nhật thông tin của một nhà cung cấp
        /// </summary>
        public static async Task<bool> UpdateSupplierAsync(Supplier supplier)
        {
            // TODO: Kiểm tra tính hợp lệ
            return await supplierDB.UpdateAsync(supplier);
        }

        /// <summary>
        /// Xóa một nhà cung cấp khỏi hệ thống
        /// </summary>
        public static async Task<bool> DeleteSupplierAsync(int supplierID)
        {
            if (await supplierDB.IsUsedAsync(supplierID))
                return false;

            return await supplierDB.DeleteAsync(supplierID);
        }

        /// <summary>
        /// Kiểm tra nhà cung cấp có đang được sử dụng hay không
        /// </summary>
        public static async Task<bool> IsUserSupplierAsync(int supplierID)
        {
            return await supplierDB.IsUsedAsync(supplierID);
        }


        //============================================================
        //== CÁC CHỨC NĂNG LIÊN QUAN ĐẾN NGƯỜI GIAO HÀNG (SHIPPER) ==
        //============================================================

        /// <summary>
        /// Tìm kiếm và lấy danh sách người giao hàng theo dạng phân trang
        /// </summary>
        public static async Task<PagedResult<Shipper>> ListShipperAsync(PaginationSearchInput input)
        {
            return await shipperDB.ListAsync(input);
        }

        /// <summary>
        /// Lấy thông tin chi tiết của một người giao hàng theo mã
        /// </summary>
        public static async Task<Shipper?> GetShipperAsync(int shipperID)
        {
            return await shipperDB.GetAsync(shipperID);
        }

        /// <summary>
        /// Bổ sung một người giao hàng mới vào hệ thống
        /// </summary>
        public static async Task<int> AddShipperAsync(Shipper shipper)
        {
            // TODO: Kiểm tra tính hợp lệ của dữ liệu
            return await shipperDB.AddAsync(shipper);
        }

        /// <summary>
        /// Cập nhật thông tin của người giao hàng
        /// </summary>
        public static async Task<bool> UpdateShipperAsync(Shipper shipper)
        {
            // TODO: Kiểm tra dữ liệu trước khi cập nhật
            return await shipperDB.UpdateAsync(shipper);
        }

        /// <summary>
        /// Xóa một người giao hàng khỏi hệ thống
        /// </summary>
        public static async Task<bool> DeleteShipperAsync(int shipperID)
        {
            if (await shipperDB.IsUsedAsync(shipperID))
                return false;

            return await shipperDB.DeleteAsync(shipperID);
        }

        /// <summary>
        /// Kiểm tra người giao hàng có đang được sử dụng trong hệ thống hay không
        /// </summary>
        public static async Task<bool> IsUsedShipperAsync(int shipperID)
        {
            return await shipperDB.IsUsedAsync(shipperID);
        }


        //============================================================
        //== CÁC CHỨC NĂNG LIÊN QUAN ĐẾN KHÁCH HÀNG (CUSTOMER) ==
        //============================================================

        /// <summary>
        /// Tìm kiếm và lấy danh sách khách hàng theo dạng phân trang
        /// </summary>
        public static async Task<PagedResult<Customer>> ListCustomerAsync(PaginationSearchInput input)
        {
            return await customerDB.ListAsync(input);
        }

        /// <summary>
        /// Lấy thông tin chi tiết của một khách hàng theo mã
        /// </summary>
        public static async Task<Customer?> GetCustomerAsync(int customerID)
        {
            return await customerDB.GetAsync(customerID);
        }

        /// <summary>
        /// Bổ sung một khách hàng mới vào hệ thống
        /// </summary>
        public static async Task<int> AddCustomerAsync(Customer customer)
        {
            // TODO: Kiểm tra tính hợp lệ của dữ liệu
            return await customerDB.AddAsync(customer);
        }

        /// <summary>
        /// Cập nhật thông tin của khách hàng
        /// </summary>
        public static async Task<bool> UpdateCustomerAsync(Customer customer)
        {
            // TODO: Kiểm tra dữ liệu trước khi cập nhật
            return await customerDB.UpdateAsync(customer);
        }

        /// <summary>
        /// Xóa một khách hàng khỏi hệ thống
        /// </summary>
        public static async Task<bool> DeleteCustomerAsync(int customerID)
        {
            if (await customerDB.IsUsedAsync(customerID))
                return false;

            return await customerDB.DeleteAsync(customerID);
        }

        /// <summary>
        /// Kiểm tra khách hàng có đang được sử dụng trong hệ thống hay không
        /// </summary>
        public static async Task<bool> IsUsedCustomerAsync(int customerID)
        {
            return await customerDB.IsUsedAsync(customerID);
        }

        /// <summary>
        /// Kiểm tra xem email của khách hàng có hợp lệ hay không (đã tồn tại trong hệ thống hay chưa).
        /// (Email hợp lệ nếu không trùng với khách hàng khác)
        /// </summary>
        /// <param name="email"></param>
        /// <param name="customerID"></param>
        /// <returns></returns>
        public static async Task<bool> ValidateCustomerEmailAsync(string email, int customerID = 0)
        {
            return await customerDB.ValidateEmailAsync(email, customerID);
        }
    }
}