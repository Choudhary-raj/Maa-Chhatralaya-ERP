# DEVELOPMENT_ROADMAP.md — Maa Chhatralaya Management Software (SaaS-Ready)

## 1. Roadmap Purpose & Current Position

* **आज हम कहाँ हैं?**
  * मास्टर डेटाबेस स्कीमा (`SCHEMA_v1.6_complete-v7.sql` with RLS hardening, privacy engine, enums, indexes, and concurrent materialized views), `PRD.md`, और 24-स्क्रीन `FRONTEND_SCREEN_BLUEPRINT.md` तैयार हो चुके हैं।
  * अब हम सेटअप और बिल्ड निष्पादन (`Phase 0` $\rightarrow$ `Phase 4A / Sprint 1` $\rightarrow$ lean `MVP`) की ओर बढ़ रहे हैं।
* **पहले क्या बनाना है?**
  * सबसे पहले **Phase 0** में Repository, Solution Structure, PostgreSQL, ASP.NET Core, Next.js, Dev Environment और CI/CD Skeleton तैयार करें।
  * उसके बाद **Phase 4A – DevOps Foundation** और **Sprint 1** के साथ Git Repository, Branch Strategy, Docker Compose, PostgreSQL Container, Redis Container, CI/CD Pipeline, Development Environment Setup, Secret Management, तथा Authentication, JWT, Refresh Tokens, Multi-Tenant Context, RBAC, Audit Framework, Tenant Settings और Privacy Engine को स्थिर करें।
* **किस क्रम में बनाना है?**
  * `Phase 0` $\rightarrow$ `Phase 4A + Sprint 1` $\rightarrow$ `Sprint 2` $\rightarrow$ `Sprint 3` $\rightarrow$ `Sprint 4` $\rightarrow$ `Sprint 7` (**Maa Chhatralaya MVP**) $\rightarrow$ `Sprint 5` $\rightarrow$ `Sprint 6` $\rightarrow$ `Sprint 8` $\rightarrow$ `Sprint 9` $\rightarrow$ `Sprint 10` $\rightarrow$ `Sprint 11` $\rightarrow$ `Sprint 12` (**Commercial SaaS**)।
* **कब MVP तैयार होगा?**
  * **Maa Chhatralaya MVP = Sprint 1 + 2 + 3 + 4 + 7** (Login, Roles, Property, Admissions, Bed Map, Attendance, Fees) पूरे होने पर कोर MVP तैयार होगा।
* **कब SaaS Version तैयार होगा?**
  * **Sprint 12** (Subscription Plans, Tenant Billing, Branch Transfers, Plan Limits, Commercial Deployment) पूरा होने पर Commercial SaaS Version तैयार होगा।

---

## 2. Phase 0 – Project Setup

* **Duration:** 1 Week
* **Deliverables:**
  * Git Repository
  * Solution Structure
  * PostgreSQL Setup
  * ASP.NET Core Setup
  * Next.js Setup
  * Development Environment
  * CI/CD Skeleton

---

## 3. Sprint-by-Sprint Delivery & Outcomes

### Phase 1 – Foundation Layer
* **Sprint 1**
  * **Deliverables:** Authentication, JWT, Refresh Tokens, Multi-Tenant Context, RBAC, Audit Framework, Tenant Settings, Privacy Engine
  * **Outcome:** User Login Working, Role Security Working, Tenant Isolation Working

### Phase 4A – DevOps Foundation (With Sprint 1)
* **Deliverables:**
  * Git Repository
  * Branch Strategy
  * Docker Compose
  * PostgreSQL Container
  * Redis Container
  * CI/CD Pipeline
  * Development Environment Setup
  * Secret Management
* **Outcome:** Repeatable containerized local/dev stack, automated CI/CD checks, and secure secret handling ready alongside Sprint 1 foundation

### Phase 2 – Property Engine
* **Sprint 2**
  * **Deliverables:** Building, Floor, Flat, Room, Bed, Live Bed Status
  * **Outcome:** 5-Level Property Structure Ready

### Phase 3 – Admissions
* **Sprint 3**
  * **Deliverables:** Customer Master, Guardian, Document Vault, Admissions, Bed Allocation, Token Booking
  * **Outcome:** Student Admission Flow Complete

### Phase 4 – Attendance & Leave
* **Sprint 4**
  * **Deliverables:** Attendance, Leave Pass, Return Tracking, Overdue Alerts
  * **Outcome:** Daily Operations Ready

### Phase 5 – Kitchen
* **Sprint 5**
  * **Deliverables:** Meal Plans, Meal Eligibility, Meal Count Engine, Kitchen Dashboard
  * **Outcome:** Kitchen Operations Ready

### Phase 6 – Delivery
* **Sprint 6**
  * **Deliverables:** Runner App, Container Delivery, Container Returns
  * **Outcome:** Tiffin Logistics Ready

### Phase 7 – Fees
* **Sprint 7**
  * **Deliverables:** Fee Installments, Payments, Discount Requests, Security Deposits
  * **Outcome:** Fee Module Ready

### Phase 8 – Accounting
* **Sprint 8**
  * **Deliverables:** Vouchers, Ledgers, PDC Engine, Trial Balance, Day Book
  * **Outcome:** CA Ready Accounting

### Phase 9 – Inventory
* **Sprint 9**
  * **Deliverables:** Inventory, Vendor Management, Stock Transactions, Maintenance, Incident Management
  * **Outcome:** Inventory + Maintenance Ready

### Phase 10 – Analytics
* **Sprint 10**
  * **Deliverables:** Occupancy Dashboard, Fee Dashboard, Meal Analytics, Revenue Analytics
  * **Outcome:** Materialized View Dashboards Ready

### Phase 11 – Communication Layer
* **Sprint 11**
  * **Deliverables:** Notifications, SMS, WhatsApp, Email, Parent Portal
  * **Outcome:** Communication Layer Ready

### Phase 12 – SaaS Expansion
* **Sprint 12**
  * **Deliverables:** Subscription Plans, Tenant Billing, Branch Transfers, Plan Limits, Commercial Deployment
  * **Outcome:** Commercial SaaS Ready

---

## 4. Maa Chhatralaya MVP & SaaS Rollout Milestones

### Lean Maa Chhatralaya MVP Scope
* **MVP Formula:** `Sprint 1 + 2 + 3 + 4 + 7` (supported by **Phase 4A – DevOps Foundation** alongside Sprint 1)
* **Included Capabilities:** Login, Roles, Property, Admissions, Bed Map, Attendance, Fees
* **MVP Launch Result:**
  * Real Students Manage
  * Real Bed Allocation
  * Real Attendance
  * Real Fee Collection

### Post-MVP to Full SaaS Sequence
1. **Kitchen & Tiffin Operations:** Complete **Sprint 5** (Kitchen) and **Sprint 6** (Delivery).
2. **Accounting, Inventory & Analytics:** Complete **Sprint 8** (Accounting), **Sprint 9** (Inventory + Maintenance), and **Sprint 10** (Materialized View Analytics).
3. **Parent & Multi-Channel Alerts:** Complete **Sprint 11** (Communication Layer).
4. **Commercial SaaS Launch:** Complete **Sprint 12** (Subscription Plans, Tenant Billing, Branch Transfers, Plan Limits, Commercial Deployment).