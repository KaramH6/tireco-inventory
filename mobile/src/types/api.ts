// Mirrors server/src/TireCo.Core/Dtos (camelCase JSON, enums as strings). Keep in step with docs/API.md.

export type Role = 'Administrator' | 'Inventory Manager' | 'Storekeeper';
export type MovementType = 'StockIn' | 'StockOut' | 'Adjustment';
export type StockStatus = 'InStock' | 'LowStock' | 'OutOfStock';
export type JobStatus = 'Open' | 'Closed';
export type ReportType = 'CurrentStock' | 'LowStock' | 'MovementHistory' | 'PartsUsed';

// Auth
export type LoginRequest = { username: string; password: string };
export type ChangePasswordRequest = { currentPassword: string; newPassword: string };
export type CurrentUser = { userId: number; fullName: string; username: string; role: Role };
export type AuthResponse = { token: string; expiresAt: string; user: CurrentUser };

// Users
export type RoleDto = { roleId: number; roleName: string };
export type UserDto = { userId: number; fullName: string; username: string; roleId: number; roleName: string; isActive: boolean; isLocked: boolean };
export type CreateUserRequest = { fullName: string; username: string; roleId: number; password: string };
export type UpdateUserRequest = { fullName: string; roleId: number };
export type ResetPasswordRequest = { newPassword: string };

// Settings and units (SettingsDto is both the GET response and the PUT request)
export type SettingsDto = {
  garageName: string; currency: string; defaultMinimumStockLevel: number;
  passwordMinLength: number; lockoutLimit: number; sessionTimeoutMinutes: number;
};
export type UnitDto = { unitId: number; name: string; abbreviation: string };
export type UnitRequest = { name: string; abbreviation: string };

export type PagedResult<T> = { items: T[]; page: number; pageSize: number; totalCount: number };

// Catalogue
export type CategoryDto = { categoryId: number; name: string };
export type CategoryRequest = { name: string };
export type ProductQuery = { search?: string; categoryId?: number; status?: StockStatus; isActive?: boolean; page?: number; pageSize?: number };
export type ProductListItem = {
  productId: number; code: string; name: string; categoryName: string; unitAbbreviation: string;
  unitPrice: number; quantityOnHand: number; minimumStockLevel: number; status: StockStatus; isActive: boolean;
};
export type ProductDetail = {
  productId: number; code: string; name: string; categoryId: number; categoryName: string; unitId: number;
  unitAbbreviation: string; unitPrice: number; quantityOnHand: number; minimumStockLevel: number;
  description: string | null; isActive: boolean; status: StockStatus; recentMovements: MovementDto[];
};
export type CreateProductRequest = {
  code: string; name: string; categoryId: number; unitId: number; unitPrice: number;
  openingQuantity: number; minimumStockLevel: number | null; description: string | null;
};
export type UpdateProductRequest = {
  code: string; name: string; categoryId: number; unitId: number; unitPrice: number;
  minimumStockLevel: number; description: string | null;
};

// Stock (movement quantity is signed: StockIn +, StockOut -, Adjustment +/-)
export type StockInRequest = { productId: number; quantity: number; movementDate: string | null; supplierName: string | null; deliveryNoteNo: string | null };
export type StockOutRequest = { productId: number; quantity: number; reason: string };
export type AdjustmentRequest = { productId: number; countedQuantity: number; reason: string };
export type MovementQuery = { productId: number; page?: number; pageSize?: number };
export type MovementDto = {
  movementId: number; productId: number; productCode: string; productName: string; userId: number; userName: string;
  jobId: number | null; movementType: MovementType; quantity: number; unitPrice: number; movementDate: string;
  reason: string | null; deliveryNoteNo: string | null; supplierName: string | null;
};
export type MovementResult = { movement: MovementDto; newQuantityOnHand: number };

// Jobs
export type OpenJobRequest = { plateNumber: string; make: string; model: string };
export type JobQuery = { status?: JobStatus; search?: string };
export type JobListItem = {
  jobId: number; jobNumber: string; plateNumber: string; make: string; model: string;
  dateOpened: string; status: JobStatus; totalPartsCost: number;
};
export type JobPartDto = {
  movementId: number; productId: number; productCode: string; productName: string;
  quantity: number; unitPrice: number; lineTotal: number; movementDate: string;
};
export type JobDetail = {
  jobId: number; jobNumber: string; plateNumber: string; make: string; model: string; dateOpened: string;
  dateClosed: string | null; status: JobStatus; openedByName: string; parts: JobPartDto[]; totalPartsCost: number;
};
export type IssuePartRequest = { productId: number; quantity: number };

// Reports
export type ReportFilter = {
  from?: string; to?: string; categoryId?: number; product?: string; type?: MovementType; user?: string; plate?: string;
};
export type CurrentStockRow = {
  code: string; name: string; category: string; unit: string; quantityOnHand: number;
  minimumStockLevel: number; status: StockStatus; unitPrice: number; stockValue: number;
};
export type LowStockRow = {
  code: string; name: string; category: string; quantityOnHand: number; minimumStockLevel: number;
  status: StockStatus; suggestedReorder: number;
};
export type MovementHistoryRow = {
  movementDate: string; productCode: string; productName: string; movementType: MovementType;
  quantity: number; unitPrice: number; userName: string; jobNumber: string | null; reason: string | null;
  supplierName: string | null; deliveryNoteNo: string | null;
};
export type PartsUsedRow = { jobNumber: string; plateNumber: string; partCount: number; totalCost: number };

// Dashboard
export type DashboardDto = {
  totalProducts: number; lowStockCount: number; outOfStockCount: number; openJobs: number; lowStockItems: ProductListItem[];
};
