API Blueprint Specification



Maa Chhatralaya Management Software (SaaS-Ready)



Version: 1.0 (with Future v1.1 Standards Included)



Status: Development Ready \& Frozen Baseline



Based On: Docs/PRD.md, Docs/SRS.md (v1.3), Docs/ERD.md (v1.2), Docs/SCHEMA.sql (v1.5)



Primary Reference Model: Maa Chhatralaya (\~100–108 students, 3 floors, 6 flats, 24 rooms, school timing 8:30 AM–4:30 PM, 4-time meals + lunch/container/tiffin delivery)



1\. API Standards \& Global Specifications



Base URL



https://api.maachhatralaya.com/api/v1





Protocol \& Headers



Transport: HTTPS Only (TLS 1.3)



Authentication Header: Authorization: Bearer <JWT\_TOKEN>



API Version Header: X-API-Version: 1.0



Content Type: application/json (unless specified as multipart/form-data)



Standard Query Parameters (Pagination \& Sorting)



All list/search endpoints adhere to the following standard query structure:



page (integer, default: 1)



pageSize (integer, default: 20, max: 100)



sortBy (string, e.g., createdAt, customerCode)



sortOrder (string, asc | desc)



Standard Response Wrappers



Success Response Format



{

&#x20; "success": true,

&#x20; "message": "Operation completed successfully",

&#x20; "data": {},

&#x20; "pagination": {

&#x20;   "page": 1,

&#x20;   "pageSize": 20,

&#x20;   "totalRecords": 108,

&#x20;   "totalPages": 6

&#x20; }

}





Error Response Format



{

&#x20; "success": false,

&#x20; "errorCode": "VALIDATION\_ERROR",

&#x20; "message": "Invalid parameter provided",

&#x20; "errors": \[

&#x20;   {

&#x20;     "field": "mobile",

&#x20;     "message": "Mobile number must be exactly 10 digits"

&#x20;   }

&#x20; ],

&#x20; "timestamp": "2026-12-04T00:57:00Z"

}





2\. Authentication APIs (/auth)



2.1 User Login



HTTP Method: POST



Endpoint: /auth/login



Request Body:



{

&#x20; "username": "admin",

&#x20; "password": "Password@123"

}





Response (200 OK):



{

&#x20; "success": true,

&#x20; "message": "Login successful",

&#x20; "data": {

&#x20;   "accessToken": "eyJhbGciOiJIUzI1NiIsInR5...",

&#x20;   "refreshToken": "d9f8a7e6c5b4a3...",

&#x20;   "expiresIn": 3600,

&#x20;   "user": {

&#x20;     "userId": 1,

&#x20;     "username": "admin",

&#x20;     "tenantId": 1,

&#x20;     "roles": \["HOSTEL\_OWNER"]

&#x20;   }

&#x20; }

}





2.2 User Logout



HTTP Method: POST



Endpoint: /auth/logout



2.3 Refresh Token



HTTP Method: POST



Endpoint: /auth/refresh



Request Body:



{

&#x20; "refreshToken": "d9f8a7e6c5b4a3..."

}





2.4 Active Sessions



HTTP Method: GET



Endpoint: /auth/sessions



2.5 Revoke Session



HTTP Method: DELETE



Endpoint: /auth/sessions/{sessionId}



3\. System \& Health Check APIs (/health)



3.1 Health Diagnostics



HTTP Method: GET



Endpoint: /health



Response (200 OK):



{

&#x20; "status": "UP",

&#x20; "database": "UP",

&#x20; "version": "1.0",

&#x20; "timestamp": "2026-12-04T00:57:00Z"

}





4\. Tenant Management APIs (/tenants)



4.1 Get Tenant Profile



HTTP Method: GET



Endpoint: /tenants/current



4.2 Update Tenant Settings



HTTP Method: PUT



Endpoint: /tenants/current



4.3 Tenant Usage Dashboard



HTTP Method: GET



Endpoint: /tenants/current/usage



Response (200 OK):



{

&#x20; "success": true,

&#x20; "data": {

&#x20;   "activeBeds": 97,

&#x20;   "activeBranches": 2,

&#x20;   "storageUsedMB": 250.45,

&#x20;   "notificationsSent": 1200

&#x20; }

}





5\. User \& Role Management APIs (/users, /security)



5.1 Create System User



HTTP Method: POST



Endpoint: /users



5.2 List Users



HTTP Method: GET



Endpoint: /users?branchId=1\&role=WARDEN\&page=1\&pageSize=20



5.3 Assign Role to User



HTTP Method: POST



Endpoint: /users/{userId}/roles



Request Body:



{

&#x20; "roleId": 3,

&#x20; "branchId": 1

}





5.4 Remove Role



HTTP Method: DELETE



Endpoint: /users/{userId}/roles/{roleId}



5.5 View Security Login Audit



HTTP Method: GET



Endpoint: /security/login-audit?page=1\&pageSize=20



6\. Property \& Live Bed Map APIs (/buildings, /floors, /flats, /rooms, /beds)



6.1 Building Management



Create Building: POST /buildings



List Buildings: GET /buildings



6.2 Floor Management



Create Floor: POST /floors



6.3 Flat Management



Create Flat: POST /flats



6.4 Room Management



Create Room: POST /rooms



6.5 Bed Management



Create Bed: POST /beds



6.6 Live 5-Color Bed Map



HTTP Method: GET



Endpoint: /beds/live-map?branchId=1



Response (200 OK):



{

&#x20; "success": true,

&#x20; "data": \[

&#x20;   {

&#x20;     "bedId": 101,

&#x20;     "bedCode": "B101",

&#x20;     "roomNo": "101",

&#x20;     "floorName": "Floor 1",

&#x20;     "state": "AVAILABLE",

&#x20;     "colorCode": "GREEN",

&#x20;     "occupant": null

&#x20;   },

&#x20;   {

&#x20;     "bedId": 102,

&#x20;     "bedCode": "B102",

&#x20;     "roomNo": "101",

&#x20;     "floorName": "Floor 1",

&#x20;     "state": "OCCUPIED",

&#x20;     "colorCode": "RED",

&#x20;     "occupant": {

&#x20;       "customerId": 45,

&#x20;       "customerCode": "MC-2026-045",

&#x20;       "fullName": "Rahul Sharma"

&#x20;     }

&#x20;   }

&#x20; ]

}





6.7 Bed Statistics Dashboard



HTTP Method: GET



Endpoint: /beds/statistics



Response (200 OK):



{

&#x20; "success": true,

&#x20; "data": {

&#x20;   "available": 11,

&#x20;   "reserved": 4,

&#x20;   "occupied": 92,

&#x20;   "notice": 3,

&#x20;   "maintenance": 2,

&#x20;   "totalCapacity": 112

&#x20; }

}





6.8 Bed State History



HTTP Method: GET



Endpoint: /beds/{bedId}/history



7\. Customer \& CRM APIs (/customers)



7.1 Register Customer



HTTP Method: POST



Endpoint: /customers



7.2 Bulk Import Customers



HTTP Method: POST



Endpoint: /customers/bulk-import



7.3 Update Customer Details



HTTP Method: PUT



Endpoint: /customers/{customerId}



7.4 Get Single Customer Profile



HTTP Method: GET



Endpoint: /customers/{customerId}



7.5 Search Customers



HTTP Method: GET



Endpoint: /customers?customerCode=\&mobile=\&status=\&page=1\&pageSize=20



7.6 Customer Lifetime Status History



HTTP Method: GET



Endpoint: /customers/{customerId}/status-history



8\. Guardian APIs (/guardians)



8.1 Add Guardian



HTTP Method: POST



Endpoint: /customers/{customerId}/guardians



8.2 Update Guardian Details



HTTP Method: PUT



Endpoint: /guardians/{guardianId}



8.3 Delete Guardian



HTTP Method: DELETE



Endpoint: /guardians/{guardianId}



9\. Document Vault APIs (/documents)



9.1 Upload Document



HTTP Method: POST



Endpoint: /documents



Content Type: multipart/form-data



Form Fields: file, customerId, documentType



9.2 List Customer Documents



HTTP Method: GET



Endpoint: /customers/{customerId}/documents



9.3 Download Document



HTTP Method: GET



Endpoint: /documents/{documentId}



10\. Admission APIs (/admissions)



10.1 Create Admission Application



HTTP Method: POST



Endpoint: /admissions



10.2 Confirm Admission



HTTP Method: POST



Endpoint: /admissions/{id}/confirm



10.3 Check-In Resident



HTTP Method: POST



Endpoint: /admissions/{id}/checkin



10.4 Checkout Resident \& Handover



HTTP Method: POST



Endpoint: /admissions/{id}/checkout



11\. Bed Allocation \& Shifting APIs (/beds)



11.1 Allocate Bed to Resident



HTTP Method: POST



Endpoint: /beds/allocate



Request Body:



{

&#x20; "customerId": 45,

&#x20; "bedId": 101,

&#x20; "allocationDate": "2026-12-04T00:00:00Z"

}





11.2 Mid-Session Bed Shift



HTTP Method: POST



Endpoint: /beds/shift



11.3 Release Bed



HTTP Method: POST



Endpoint: /beds/release



12\. Attendance APIs (/attendance)



12.1 Mark Single Attendance



HTTP Method: POST



Endpoint: /attendance



12.2 Bulk Upload Attendance



HTTP Method: POST



Endpoint: /attendance/bulk-upload



12.3 Daily Attendance Summary



HTTP Method: GET



Endpoint: /attendance/daily?date=2026-12-04



12.4 Monthly Attendance Report



HTTP Method: GET



Endpoint: /attendance/monthly?month=12\&year=2026



13\. Leave \& Gate Pass APIs (/leave-passes)



13.1 Create Leave / Outing Pass



HTTP Method: POST



Endpoint: /leave-passes



13.2 Approve Leave Pass



HTTP Method: POST



Endpoint: /leave-passes/{id}/approve



13.3 Mark Return Entry



HTTP Method: POST



Endpoint: /leave-passes/{id}/return



13.4 Overdue Outing Report



HTTP Method: GET



Endpoint: /leave-passes/overdue



14\. Visitor Management APIs (/visitors)



14.1 Register Visitor Entry



HTTP Method: POST



Endpoint: /visitors



14.2 Check-In Visitor



HTTP Method: POST



Endpoint: /visitors/{id}/checkin



14.3 Check-Out Visitor



HTTP Method: POST



Endpoint: /visitors/{id}/checkout



15\. Meal Eligibility \& Headcount APIs (/meal-plans, /meal-eligibility)



15.1 Create Meal Plan



HTTP Method: POST



Endpoint: /meal-plans



15.2 Assign Meal Plan to Resident



HTTP Method: POST



Endpoint: /meal-plans/assign



15.3 Get Daily Meal Eligibility



HTTP Method: GET



Endpoint: /meal-eligibility?date=2026-12-04



15.4 Kitchen Live Meal Headcount



HTTP Method: GET



Endpoint: /meal-eligibility/headcount



16\. Tiffin Delivery \& Container Tracking APIs (/container-deliveries)



16.1 Create Delivery Route



HTTP Method: POST



Endpoint: /container-deliveries



16.2 Mark Container Delivered



HTTP Method: POST



Endpoint: /container-deliveries/{id}/delivered



16.3 Mark Container Returned



HTTP Method: POST



Endpoint: /container-deliveries/{id}/returned



17\. Fee Schedule \& Installment APIs (/fees)



17.1 Generate Fee Installments



HTTP Method: POST



Endpoint: /fees/installments/generate



17.2 View Outstanding Fees



HTTP Method: GET



Endpoint: /fees/outstanding?branchId=1\&page=1\&pageSize=20



17.3 Waive / Discount Fee (Owner Override)



HTTP Method: POST



Endpoint: /fees/{installmentId}/waive



18\. Payment Collection APIs (/payments)



18.1 Record Fee Payment



HTTP Method: POST



Endpoint: /payments



Request Body:



{

&#x20; "customerId": 45,

&#x20; "installmentId": 5,

&#x20; "amount": 10000.00,

&#x20; "paymentMode": "UPI",

&#x20; "referenceNo": "UPI/1234567890"

}





18.2 Bulk Record Payments



HTTP Method: POST



Endpoint: /payments/bulk-upload



18.3 View Payment History



HTTP Method: GET



Endpoint: /payments?customerId=45\&page=1\&pageSize=20



19\. Post-Dated Cheque (PDC) Engine APIs (/pdc-cheques)



19.1 Add PDC Cheque



HTTP Method: POST



Endpoint: /pdc-cheques



19.2 Deposit PDC Cheque



HTTP Method: POST



Endpoint: /pdc-cheques/{id}/deposit



19.3 Mark PDC Cheque Bounced



HTTP Method: POST



Endpoint: /pdc-cheques/{id}/bounce



19.4 Replace Bounced PDC (Parent-Child Chain)



HTTP Method: POST



Endpoint: /pdc-cheques/{id}/replace



20\. Security Deposit Ledger APIs (/security-deposits)



20.1 Collect Security Deposit



HTTP Method: POST



Endpoint: /security-deposits



20.2 Calculate Final Checkout Settlement



HTTP Method: POST



Endpoint: /security-deposits/{id}/calculate-settlement



20.3 Execute Refund



HTTP Method: POST



Endpoint: /security-deposits/{id}/refund



21\. CA-Ready Accounting APIs (/vouchers, /reports)



21.1 Create Accounting Voucher



HTTP Method: POST



Endpoint: /vouchers



21.2 Post Voucher to Ledger



HTTP Method: POST



Endpoint: /vouchers/{id}/post



21.3 Reverse Posted Voucher



HTTP Method: POST



Endpoint: /vouchers/{id}/reverse



21.4 Get Trial Balance Report



HTTP Method: GET



Endpoint: /reports/trial-balance?branchId=1



21.5 Get Balance Sheet Report



HTTP Method: GET



Endpoint: /reports/balance-sheet?branchId=1



21.6 Get Profit \& Loss Report



HTTP Method: GET



Endpoint: /reports/profit-loss?branchId=1



22\. Kitchen \& Inventory APIs (/items, /purchases, /stock)



22.1 Create Item Master



HTTP Method: POST



Endpoint: /items



22.2 Record Vendor Purchase



HTTP Method: POST



Endpoint: /purchases



22.3 Stock Inward



HTTP Method: POST



Endpoint: /stock/inward



22.4 Stock Issue



HTTP Method: POST



Endpoint: /stock/issue



22.5 Stock Ledger Report



HTTP Method: GET



Endpoint: /stock/ledger?itemId=5



23\. Versioned Notification APIs (/notification-templates, /notifications)



23.1 Create Template Master



HTTP Method: POST



Endpoint: /notification-templates



23.2 Add New Template Version



HTTP Method: POST



Endpoint: /notification-templates/{templateId}/versions



23.3 Dispatch Notification



HTTP Method: POST



Endpoint: /notifications/send



23.4 Check Notification Delivery Status



HTTP Method: GET



Endpoint: /notifications/{id}/status



24\. Audit \& Compliance APIs (/audit-logs)



24.1 Search Append-Only Audit Trail



HTTP Method: GET



Endpoint: /audit-logs?entity=beds\&user=1\&dateFrom=2026-12-01\&dateTo=2026-12-04\&page=1\&pageSize=20



25\. Operational Dashboards (/dashboard)



25.1 Owner Master Dashboard



HTTP Method: GET



Endpoint: /dashboard/owner



Response (200 OK):



{

&#x20; "success": true,

&#x20; "data": {

&#x20;   "occupiedBeds": 97,

&#x20;   "availableBeds": 11,

&#x20;   "outstandingFees": 250000.00,

&#x20;   "todayDeliveries": 48

&#x20; }

}





25.2 Warden Operational Dashboard



HTTP Method: GET



Endpoint: /dashboard/warden



25.3 Kitchen \& Meal Dashboard



HTTP Method: GET



Endpoint: /dashboard/kitchen



25.4 Reports \& Analytics Dashboard



HTTP Method: GET



Endpoint: /dashboard/reports

