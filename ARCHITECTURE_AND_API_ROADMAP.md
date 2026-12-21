# Markss Retail Suite — API Conversion & Module Analysis

**Source WebForms Project:** `C:\Users\MARKSS\OneDrive\Documents\ALL codes\Markss_Retail_Suite`  
**Restored Database:** `VYAPTI_RETAIL_SOLUTION_3.0` (on `localhost`)  
**Total Modules:** 5 Module Folders + 1 Root/Shared Module = **6 Logical Modules**  
**Total Active `.aspx` Pages:** 52 pages (excluding `Tag_PO_Creation_Old.aspx`)

---

## 1. Module & Component Breakdown

### Module 1: Root / Auth & Legacy Dashboards (12 pages + 2 helpers)
Shared entry points, authentication, and top-level dashboards.
- **Auth & Layout:** `login.aspx`, `index.aspx`, `Retail_Suite.Master.cs`, `PatelHelper.cs`
- **Dashboards:** `Dashboards.aspx`, `HO_Dashboard.aspx`, `Store_Dashboard.aspx`, `Warehouse_Dashboard.aspx`, `Reports_Dashboard.aspx`
- **Shared Operations:** `GRN_Details.aspx`, `Invoice_Generation.aspx`, `Invoice_Receiving.aspx`, `Supplier_Management.aspx`, `Tag_PO_Creation.aspx`, `View_Work_Order_Details.aspx`
- **Estimated APIs:** ~10–12 endpoints (Login/JWT, Refresh/Profile, Dashboard summaries, Shared GRN/Invoice/WorkOrder views)

---

### Module 2: `Configuration_Module` (1 page)
System configuration and user access control.
- `User_Master.aspx` (User CRUD, role assignment, status)
- `Config_Module.Master.cs`
- **Estimated APIs:** ~4–5 endpoints (`GET/POST/PUT/DELETE /api/config/users`, `GET /api/config/roles`)

---

### Module 3: `HQ_Operations` (24 active pages)
The largest module — covers all Head Office master data, tagging, POs, and stock movement.
- **Dashboard:** `HQ_Dashboard.aspx`
- **Master Data (13 pages):**
  - `Brand_Master.aspx`
  - `Category_Master.aspx`
  - `Department_Master.aspx`
  - `Designation_Master.aspx`
  - `EAN_Master.aspx`
  - `Employee_Master.aspx`
  - `HSN_Master.aspx`
  - `Location_Master.aspx`
  - `Material_Master.aspx`
  - `Product_Master.aspx`
  - `Reader_Master.aspx`
  - `Store_Registration.aspx`
  - `Vendor_Master.aspx`
  - `Warehouse_Master.aspx`
- **Operations & Tagging (10 pages):**
  - `HU_Creation.aspx` & `View_HU_Details.aspx`
  - `Tag_Creation.aspx`, `Tag_PO_Creation.aspx` *(note: `Tag_PO_Creation_Old.aspx` is legacy)*
  - `Work_Order_Creation.aspx` & `View_Work_Order_Details.aspx`
  - `Inter_Branch_Transfer.aspx`
  - `Logistics_Planning.aspx`
  - `Stock_Movement.aspx`
- **Estimated APIs:** ~45–55 endpoints (CRUD for 14 masters + HU/Tag/PO/WorkOrder/Transfer/Logistics/StockMovement actions)

---

### Module 4: `Vendor_Management_System` (5 pages)
Vendor portal for ASN, tag creation/acknowledgement, and work orders.
- `Vendor_Dashboard.aspx`
- `ASN_Details.aspx`
- `Tag_Creation.aspx`
- `Tag_Receive_Ack.aspx`
- `Work_Order_Details.aspx`
- **Estimated APIs:** ~10–12 endpoints

---

### Module 5: `Warehouse_Management_System` (6 pages)
WMS inbound, QC, putaway, and HU tracking.
- `Warehouse_Dashboard.aspx`
- `Inbound_Receiving.aspx` & `View_Receiving_Details.aspx`
- `Quality_Check.aspx`
- `Putaway.aspx`
- `View_HU_Details.aspx`
- **Estimated APIs:** ~12–15 endpoints

---

### Module 6: `Store_Operations` (2 pages)
Store-level dashboard and Goods Receipt Confirmation (GRC).
- `Store_Operations_Dashboard.aspx`
- `View_GRC_Details.aspx`
- **Estimated APIs:** ~5–6 endpoints

---

## 2. Total API Count Estimate

| Module | Pages | Estimated API Endpoints |
| :--- | :---: | :---: |
| Root / Auth / Shared | 12 | 10–12 |
| Configuration_Module | 1 | 4–5 |
| HQ_Operations | 24 | 45–55 |
| Vendor_Management_System | 5 | 10–12 |
| Warehouse_Management_System | 6 | 12–15 |
| Store_Operations | 2 | 5–6 |
| **Total** | **50+** | **~86–105 endpoints** |

*(Note: Many masters share `SP_MASTER` / `SP_HQ_OPERATION` with a `@status` or `@action` parameter, so consolidating CRUD patterns will keep the controller count clean — around 12–15 ASP.NET Core Controllers.)*

---

## 3. Database Alignment (`VYAPTI_RETAIL_SOLUTION_3.0`)

The restored database already has **14 Stored Procedures** that map directly to these modules:
- **Auth / Employees:** `SP_EMPLOYEE_MASTER`
- **Masters:** `SP_MASTER`, `SP_MASTER1`
- **HQ:** `SP_HQ_OPERATION`, `SP_HQ_OPERATION_091226`
- **VMS:** `SP_VMS`, `SP_VMS_091226`
- **WMS:** `SP_WMS`, `SP_WMS_091226`
- **HU & Inventory / APIs:** `SP_HU_DETAILS`, `SP_HU_DETAILS_API`, `SP_INVENTORY_DETAILS_API`, `SP_API`
- **POS Demo:** `SP_RFID_POS_DEMO`

---

## 4. How to Convert the Project into APIs (Step-by-Step)

1. **Create ASP.NET Core Web API (.NET 8)** in `C:\Users\MARKSS\OneDrive\Documents\ALL codes\Markss retail suit api`.
2. **Replace `Session[]` with JWT + Role-Based Access Control (RBAC):**
   - Inspect `login.aspx.cs` and `Retail_Suite.Master.cs` to extract exact roles, session keys, and menu permissions.
   - Issue JWT tokens with `Role`, `UserId`, `StoreCode`/`WarehouseCode`/`VendorCode` claims.
   - Protect controllers with `[Authorize(Roles = "...")]`.
3. **Database Layer (Dapper / `SqlConnection`):**
   - Call the existing stored procedures (`SP_HQ_OPERATION`, `SP_VMS`, `SP_WMS`, `SP_MASTER`, etc.) directly, matching their exact `@action`/`@status` parameters.
4. **Convert Module by Module (Incremental):**
   - **Phase 1:** Auth (`login.aspx.cs`) + `Configuration_Module` (`User_Master.aspx`)
   - **Phase 2:** `HQ_Operations` (Masters first, then Transactions: PO, Work Order, HU, Stock Movement)
   - **Phase 3:** `Vendor_Management_System`
   - **Phase 4:** `Warehouse_Management_System`
   - **Phase 5:** `Store_Operations` & Dashboards
