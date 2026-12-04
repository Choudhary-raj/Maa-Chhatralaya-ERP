\## Point 01 — Foundation Baseline Setup (User Roles, Permissions, Business Modes \& Accounting Suite)



\### 1. Vision, Rollout Strategy \& Business Modes

\* \*\*Primary Reference Site:\*\* Maa Chhatralaya (\~100–108 students, 3 floors, 6 flats, 24 rooms, school timing \~8:30–4:30)

\* \*\*Rollout Strategy:\*\* Build SaaS-ready multi-tenant architecture, stabilize and test first at Maa Chhatralaya, then scale to other hostels/PGs/messes

\* \*\*Selectable Business Modes:\*\*

&#x20; 1. `ONLY\_HOSTEL`: Residential room/bed management with 2-step meal/kitchen/lunch delivery for residents (external mess features hidden; `lunchContainerDelivery` toggle controlled cleanly without external tiffin confusion)

&#x20; 2. `ONLY\_MESS`: Mess/tiffin center operations only (room/bed management features hidden)

&#x20; 3. `COMBINED`: Hostel + External Mess unified under one dashboard, kitchen, staff, and accounting suite

\* \*\*Mode Switch \& Member Conversion Rules:\*\*

&#x20; \* Switching business modes preserves existing historical data and dynamically shows/hides relevant modules/options

&#x20; \* External Mess member ↔ Hostel Resident conversion updates service/profile while preserving member ID and historical ledger/records

\* \*\*Setup Presets:\*\* Supports `HOSTEL`, `PG`, and `COLLEGE` presets alongside business modes



\### 2. User Roles \& Permission Matrix

\* \*\*Super Admin (`PLATFORM\_SUPER\_ADMIN`):\*\* Manages SaaS tenants/hostels, subscription plans/validity/bed limits, and data privacy modes (`FULL`, `MASKED`, `APPROVAL`) with logged access reason; tenant data privacy is strictly respected and platform actions remain at platform/audit level

\* \*\*Hostel Owner / Admin:\*\* Multi-branch switching and combined/separate branch view; full operational, financial, accounting/P\&L, discount/waiver approval, and staff permission control

\* \*\*Warden / Manager \& Staff:\*\* Floor/scope-aware daily operations—admissions entry (owner approval where required), bed allocation, attendance, gate pass/leave, and maintenance tickets (no profit-loss or unauthorized financial delete)

\* \*\*Mess / Kitchen Incharge:\*\* Meal counts by plan (`ONLY\_STAY` / `Breakfast` / `Lunch` / `Snacks` / `Dinner`) and lunch location split (`Hostel Dining`, `School Bulk Container`, `Individual Tiffin`), weekly menu, and ration/kitchen stock

\* \*\*Delivery Staff (Runner):\*\* Route-wise tiffin/container delivery confirmation with timestamp and empty container return tracking (`-` / `+` and carry-forward pending containers)

\* \*\*Parent / Student Portal:\*\* Attendance \& leave alerts, lunch delivery updates, fee receipts/PDC status, and mess menu visibility

\* \*\*Optional Accountant:\*\* Fee, expense, and voucher entry with ledger visibility, without destructive delete rights; custom role builder supports role comparison and granular permission overrides



\### 3. Accounting, Governance \& Audit Baseline

\* \*\*Unified Financial Ledger \& P\&L Suite:\*\* CA-ready double-entry accounting, expense/income tracking, mess P\&L vs. stay margin, refundable security deposit tracked separately under Balance Sheet Liability, and period/day/month/year locks

\* \*\*Owner Override \& Immutable Audit Log:\*\* Discounts, PDC bounce penalties/waivers, permission/privacy/floor-scope changes, and overrides require actor, timestamp, summary, and compulsory reason in an append-only audit log

```\[cite: 1, 2, 3, 4, 5, 6]

