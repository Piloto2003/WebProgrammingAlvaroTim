# MyHotels | Client application and REST API

**Álvaro García Dale · Developer B**  
Programação Web · ISEC, Coimbra · 2026/2027

## 1. Objective and scope

MyHotels lets guests compare accommodation, choose dates and book rooms at one hotel. Guests can prepare a basket before signing in. The application requires an active client account only when the guest is ready to book or wants to see previous reservations.

My contribution covers the REST API, the contracts exchanged with the clients, the shared booking interface and the Web and .NET MAUI hosts. The API uses the project's existing database model. The management application handles account approval and the hotel's decision on each reservation.

## 2. Architecture

The solution uses .NET 8 and C# 12. Both clients use the same Razor components and HTTP services. This keeps the booking rules and the way prices are displayed consistent across hosts.

| Project | Responsibility |
| --- | --- |
| `MyHotels.Contracts` | Defines the data transfer objects for the catalogue, accounts, checkout requests and receipts. It also defines the quantity and monetary limits shared by the API and clients. |
| `MyHotels.API` | Exposes ASP.NET Core endpoints, authenticates clients, validates bookings and accesses SQL Server through Entity Framework Core. |
| `MyHotels.Shared` | Contains the Razor class library, HTTP clients, authentication state, basket, checkout, shared CSS and slider controls. |
| `MyHotels.Web` | Hosts the shared storefront using Blazor Interactive Server. |
| `MyHotels.Maui` | Hosts the same storefront inside a native `BlazorWebView`. |

For a booking, `Carrinho.razor` sends a `CheckoutRequest` through `BookingClient`. The controller identifies the client from the validated JWT. `BookingService` checks the business rules and `BookingRepository` reads inventory and saves the reservation. The API returns a `BookingReceipt` containing the reservation ID, hotel, dates, total and payment status.

## 3. Client experience

### Browsing and filtering

`Home.razor` presents two horizontal selectors, one for hotels and aparthotels and another for room categories. Selecting a hotel refreshes the available categories and room cards. Guests can inspect room details, load more results and add rooms to their basket.

A banner below the catalogue selects a random featured room. If no room is marked as featured, the API chooses another bookable room. If none are available, the page hides the banner.

### Sign-in and checkout

The header keeps the basket count visible while the guest browses. Signing in preserves the current basket. `JwtAuthStateProvider` stores the session in memory and updates the interface when the client signs in, signs out or the token expires.

The checkout page shows the nightly subtotal, the number of nights and the total. Changing a quantity or date clears payment consent. A successful checkout clears the basket and displays the receipt. Signing out clears the basket and removes the previous client's receipt and recent history.

## 4. Business rules

| Rule | Behaviour |
| --- | --- |
| Account approval | Registration assigns the `Client` role and the status `Pending`. Staff must activate the account before the client can sign in. |
| One hotel per booking | All items must share the same hotel. The basket combines repeated additions of the same room type. The API rejects duplicate lines in a submitted request. |
| Quantity | Each room type must have between 1 and 100 units in the request, subject to availability on every night. |
| Dates | Check-in cannot be earlier than the server's current date. Check-out must be later than check-in. Another guest may arrive on the previous guest's departure date. |
| Price | The API reads the current nightly rate and compares it with the price shown in the basket. A changed rate requires the guest to review the room again. |
| Availability | All reservations except rejected ones occupy rooms. The requested quantity plus the highest occupancy during the stay must fit within physical capacity. |
| Payment | The guest must explicitly confirm a simulated payment. A successful booking has `IsPaid = true` and `Status = Pending` until staff review it. No money changes hands. |
| Privacy | The API returns only reservations belonging to the authenticated client. It obtains the client ID from the token's `sub` claim. |

### Worked example

A guest chooses three Atlantic Twin Rooms at €125 per room per night, arriving on 25 December and leaving on 27 December.

| Calculation | Result |
| --- | ---: |
| 3 rooms × €125.00 | €375.00 per night |
| 27 December − 25 December | 2 nights |
| €375.00 × 2 nights | **€750.00 total** |

The API checks availability separately for each room type. Suppose a hotel has two units and one is booked on Friday while another is booked on Saturday. A guest can still book one unit for both nights. Adding the two existing bookings together would incorrectly show that the hotel was full. `BookingService.Peak` tracks arrivals and departures to find the busiest night.

On SQL Server, checkout uses a serializable transaction and a hotel-specific application lock. The service validates every line before saving the reservation and its items together. If any line fails validation, the order is rolled back.

## 5. REST API

The API exposes Swagger UI at [the local Swagger page](https://localhost:7215/swagger) in Development. The default CORS configuration allows the Web origin at `https://localhost:7213`.

To test a protected route in Swagger, sign in through `POST /api/auth/login` with an active demo account. Copy the returned `accessToken` into **Authorize** without the `Bearer` prefix. A successful call to `GET /api/auth/me` returns the client ID and the status `Active`.

| Method | Route | Access | Purpose |
| --- | --- | --- | --- |
| GET | `/health` | Public | Check that the API process responds. |
| GET | `/api/hotels` | Public | List active hotels. |
| GET | `/api/categories` | Public | List categories, optionally filtered by `hotelId`. |
| GET | `/api/accommodations` | Public | Filter by `hotelId` and `categoryId`, with `page` and `pageSize` pagination. |
| GET | `/api/accommodations/{id}` | Public | Return one bookable room type. |
| GET | `/api/accommodations/featured` | Public | Select a room for the featured banner. |
| POST | `/api/auth/register` | Public | Create a pending client account. |
| POST | `/api/auth/login` | Public | Validate credentials and issue a 30-minute JWT to an eligible client. |
| GET | `/api/auth/me` | Client | Return the authenticated client's ID and account status. |
| POST | `/api/reservations` | Client | Validate the stay and record a simulated payment. |
| GET | `/api/reservations/mine` | Client | Return the client's reservations, newest first. |

### Example checkout request

The following example assumes that accommodation 1 has three units available at €125 each. The client sends the expected rate so the API can detect a price change. The server calculates the total.

```json
{
  "checkInDate": "2027-01-15",
  "checkOutDate": "2027-01-17",
  "items": [
    {
      "accommodationId": 1,
      "quantity": 3,
      "expectedUnitPrice": 125.00
    }
  ],
  "confirmSimulatedPayment": true
}
```

Validation and business errors use `ProblemDetails` with a machine-readable `code`. The client distinguishes an invalid request (`400`), invalid credentials or a missing session (`401`), denied access (`403`), a missing resource (`404`) and a booking conflict (`409`). A conflict can occur if another guest books the last unit or the nightly rate changes while the basket is open.

## 6. Verification

The local test environment used synthetic accounts and a temporary SQLite database. The project uses SQL Server LocalDB for development. The SQLite tests omitted the SQL Server application lock and simulated staff approval and rejection by changing record status.

| Area | Observed result |
| --- | --- |
| Client login | Manual sign-in succeeded on the local Web application. Automated checks also verified that pending accounts cannot sign in. |
| API and Razor components | All 63 checks passed in five consecutive runs. Coverage included invalid dates, mixed hotels, price changes, rollback, account isolation and sign-out. |
| Occupancy | Five fixed cases and 10,000 seeded random cases matched a reference calculation that counts occupied units night by night. |
| Browser checkout | Chromium completed a simulated €750 booking against the test API. The receipt and the client's history agreed on the amount and payment status. |
| Responsive layout | The Web interface passed horizontal overflow checks at selected viewport widths from 320 to 1,366 CSS pixels. The hotel slider moved in both directions. |
| Local API connectivity | Eight anonymous checks passed. The signed-in Web panel passed ten checks, including the account and reservation history endpoints. |

### Reproducing the checks

Run the first two commands from the solution root with the .NET 8 SDK. The third command requires the local API to be running with a populated demonstration catalogue.

```powershell
dotnet run --project Documentation/FlowQA
dotnet run --project Documentation/CheckoutChecks
dotnet run --project Documentation/TunnelQA -- --local
```

For a live Dev Tunnel check, run `dotnet run --project Documentation/TunnelQA` and enter the API's HTTPS tunnel URL. After all eight requests pass, rebuild Web and MAUI in Debug. In each host, expand **Connection check · Debug**, verify that the target reads **Dev Tunnel**, then run the checks before and after signing in.

## 7. Difficulties and critical assessment

**Availability across several nights.** Counting all overlapping reservations together can reject a valid stay. Tracking changes in occupancy by date solved this problem. The nightly reference calculation provided an independent way to verify the result.

**Session changes and interrupted payments.** The checkout clears private results when the account changes. If the connection drops during submission, the guest can inspect recent bookings before retrying. A persistent request identifier would provide stronger protection against duplicate submissions. The in-memory basket and session can also be lost after a full reload or application restart.

**Integration limits.** The local results establish that the booking flow works in the browser with the test database. Live Dev Tunnel access, native MAUI execution on Windows and Android, and concurrent requests for the last unit on SQL Server remain unverified. A further integration check should confirm that staff rejection releases the occupied dates exactly once without increasing the hotel's physical capacity.
