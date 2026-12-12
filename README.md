# YazSat API — Kurulum ve Kullanım Kılavuzu

## Gereksinimler
- .NET 9 SDK
- PostgreSQL 15+
- pgAdmin veya psql

---

## 1. Veritabanı

pgAdmin'de `yazsat` adlı veritabanını oluşturun (zaten mevcutsa atlanabilir).
Daha önce oluşturulan `yazsat_schema_v2.sql` dosyasını çalıştırın — tablolar, trigger'lar ve seed data hazırdır.

---

## 2. Yapılandırma

`src/YazSat.API/appsettings.Development.json` içinde:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Port=5432;Database=yazsat;Username=postgres;Password=SIFRENIZ;"
  },
  "Jwt": {
    "Secret": "En-az-32-karakter-uzun-secret-key-yazin!"
  }
}
```

---

## 3. EF Core Migration

EF Core, `yazsat_schema_v2.sql` ile oluşturulan tablolara bağlanır.
İlk migration'ı oluşturmak ve uygulamak için:

```bash
cd src/YazSat.Infrastructure
dotnet ef migrations add InitialCreate --startup-project ../YazSat.API
dotnet ef database update --startup-project ../YazSat.API
```

> **Not:** Tablolar zaten SQL ile oluşturulduysa `--idempotent` flag'i kullanın.

---

## 4. Çalıştır

```bash
cd src/YazSat.API
dotnet run
```

Swagger UI: http://localhost:5000/swagger

---

## 5. Test Kullanıcıları (seed data)

| E-posta | Şifre | Rol |
|---------|-------|-----|
| admin@yazsat.com | password | admin + developer |
| ahmet@dev.com | password | developer |
| partner@yazsat.com | password | seller |
| firma@ornek.com | password | customer |

---

## 6. API Endpoints

### Auth
| Method | Endpoint | Açıklama |
|--------|----------|----------|
| POST | /api/v1/auth/login | Giriş |
| POST | /api/v1/auth/register | Kayıt |
| POST | /api/v1/auth/refresh | Token yenile |
| POST | /api/v1/auth/logout | Çıkış |
| GET  | /api/v1/auth/me | Profil |

### Products
| Method | Endpoint | Açıklama | Yetki |
|--------|----------|----------|-------|
| GET  | /api/v1/products | Yayınlanan ürünler | Public |
| GET  | /api/v1/products/admin | Tüm ürünler | Admin |
| GET  | /api/v1/products/{idOrSlug} | Ürün detayı | Public |
| POST | /api/v1/products | Yeni ürün | Developer |
| PUT  | /api/v1/products/{id} | Güncelle | Developer |
| POST | /api/v1/products/{id}/submit | İncelemeye gönder | Developer |
| POST | /api/v1/products/{id}/approve | Onayla | Admin |
| POST | /api/v1/products/{id}/reject | Reddet | Admin |
| POST | /api/v1/products/{id}/publish | Yayınla | Developer/Admin |

### Orders
| Method | Endpoint | Açıklama | Yetki |
|--------|----------|----------|-------|
| GET  | /api/v1/orders | Sipariş listesi | Auth |
| GET  | /api/v1/orders/{id} | Sipariş detayı | Auth |
| POST | /api/v1/orders | Sipariş oluştur | Auth |

### Tickets
| Method | Endpoint | Açıklama | Yetki |
|--------|----------|----------|-------|
| GET  | /api/v1/tickets | Ticket listesi | Auth |
| GET  | /api/v1/tickets/{id} | Ticket detayı | Auth |
| POST | /api/v1/tickets | Yeni ticket | Auth |
| POST | /api/v1/tickets/{id}/messages | Mesaj ekle | Auth |
| PATCH| /api/v1/tickets/{id} | Güncelle | Auth |

### Users (Admin)
| Method | Endpoint | Açıklama |
|--------|----------|----------|
| GET  | /api/v1/users | Kullanıcı listesi |
| PATCH| /api/v1/users/{id}/toggle-active | Aktif/pasif |

### Dashboard (Admin)
| Method | Endpoint | Açıklama |
|--------|----------|----------|
| GET  | /api/v1/dashboard/stats | KPI istatistikleri |

---

## 7. Solution Yapısı

```
YazSat.sln
├── src/
│   ├── YazSat.Domain/          ← İş kuralları, entity'ler, interface'ler
│   │   ├── Common/             ← BaseEntity, IDomainEvent
│   │   ├── Entities/           ← Core, Catalog, Commerce, Partner, Support
│   │   ├── Enums/
│   │   ├── Events/             ← Domain events
│   │   ├── Exceptions/         ← Domain exceptions
│   │   ├── Interfaces/         ← Repository + Service interface'leri
│   │   └── ValueObjects/
│   │
│   ├── YazSat.Application/     ← CQRS: Command/Query handler'lar
│   │   ├── Common/             ← Behaviors (Validation, Logging, Transaction)
│   │   └── Features/           ← Auth, Products, Orders, Tickets, Users, Dashboard
│   │
│   ├── YazSat.Infrastructure/  ← EF Core, Servisler
│   │   ├── Persistence/        ← DbContext, Configurations, Repositories, UoW
│   │   └── Services/           ← JWT, BCrypt, Email, iyzico, Slug
│   │
│   └── YazSat.API/             ← ASP.NET Core Web API
│       ├── Controllers/V1/     ← Auth, Products, Orders, Tickets, Users, Dashboard
│       ├── Middleware/         ← Global exception handler
│       ├── Program.cs
│       └── appsettings*.json
│
└── tests/
    └── YazSat.UnitTests/       ← Domain entity testleri (xUnit + FluentAssertions)
```

---

## 8. Unit Test Çalıştırma

```bash
cd tests/YazSat.UnitTests
dotnet test
```

Test kapsamı: Product state machine (8 test), User entity (4 test), Ticket SLA (4 test)

---

## 9. Production Checklist

- [ ] `appsettings.json` içindeki `Jwt:Secret` değerini güçlü bir key ile değiştirin
- [ ] iyzico anahtarlarını production endpoint'lerine güncelleyin (`https://api.iyzipay.com`)
- [ ] E-posta SMTP ayarlarını yapılandırın
- [ ] `EnableDetailedErrors` → `false`
- [ ] CORS origins'i production domain'leri ile kısıtlayın
- [ ] Serilog PostgreSQL sink'i etkinleştirin (isteğe bağlı)
