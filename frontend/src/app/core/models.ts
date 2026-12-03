// Tipos que reflejan los contratos del API (VehicleRental.API).
// Las fechas llegan como texto ISO en UTC ("...Z"); las fechas sin hora (DateOnly) como "AAAA-MM-DD".

export type UserRole = 'Customer' | 'Admin';
export type UserStatus = 'PendingVerification' | 'Active' | 'Suspended' | 'Inactive';
export type VerificationStatus = 'Pending' | 'Verified' | 'Rejected';
export type ProviderType = 'Individual' | 'RentACarCompany';
export type VehicleCategory = 'Economy' | 'Compact' | 'Sedan' | 'Suv' | 'Pickup' | 'Van' | 'Luxury';
export type TransmissionType = 'Manual' | 'Automatic';
export type FuelType = 'Gasoline' | 'Diesel' | 'Hybrid' | 'Electric' | 'Lpg';
export type VehicleStatus = 'Draft' | 'Active' | 'Inactive' | 'UnderMaintenance';
export type ReservationStatus = 'Pending' | 'Confirmed' | 'Active' | 'Completed' | 'Cancelled';
export type ReservationParty = 'Renter' | 'Provider' | 'Admin' | 'System';
export type SecurityDepositStatus = 'Pending' | 'Held' | 'Released' | 'Retained';
export type DamageClaimStatus = 'Submitted' | 'UnderReview' | 'Accepted' | 'Rejected';
export type InspectionType = 'Delivery' | 'Return';
export type DocumentType = 'Registration' | 'Insurance' | 'TaxSticker' | 'TechnicalInspection' | 'Other';
export type EvidenceType = 'Photo' | 'Video' | 'Document';
export type VehicleSortOption = 'Recommended' | 'PriceAscending' | 'PriceDescending' | 'Newest' | 'TopRated';
export type ReservationRole = 'renter' | 'host' | 'admin';

export const VEHICLE_CATEGORIES: VehicleCategory[] = ['Economy', 'Compact', 'Sedan', 'Suv', 'Pickup', 'Van', 'Luxury'];
export const TRANSMISSIONS: TransmissionType[] = ['Automatic', 'Manual'];
export const FUEL_TYPES: FuelType[] = ['Gasoline', 'Diesel', 'Hybrid', 'Electric', 'Lpg'];
export const DOCUMENT_TYPES: DocumentType[] = ['Registration', 'Insurance', 'TaxSticker', 'TechnicalInspection', 'Other'];

export interface PagedResult<T> {
  items: T[];
  total: number;
  page: number;
  pageSize: number;
  totalPages: number;
}

export interface ProblemDetails {
  title?: string;
  detail?: string;
  status?: number;
  code?: string;
  errors?: Record<string, string[]>;
}

// ---------- Sesión ----------

export interface HostSummary {
  providerId: number;
  type: ProviderType;
  verificationStatus: VerificationStatus;
  companyName: string | null;
}

export interface SessionUser {
  id: number;
  firstName: string;
  lastName: string;
  email: string;
  phoneNumber: string;
  role: UserRole;
  status: UserStatus;
  emailConfirmed: boolean;
  renterVerificationStatus: VerificationStatus;
  renterDocumentsSubmitted: boolean;
  renterVerificationNotes: string | null;
  canRent: boolean;
  dateOfBirth: string | null;
  driverLicenseExpiration: string | null;
  host: HostSummary | null;
  mustAcceptTerms: boolean;
  currentTermsVersion: string;
  currentPrivacyVersion: string;
}

export interface AuthResponse {
  accessToken: string;
  accessTokenExpiresAt: string;
  refreshToken: string;
  refreshTokenExpiresAt: string;
  user: SessionUser;
}

export interface RegisterRequest {
  firstName: string;
  lastName: string;
  email: string;
  phoneNumber: string;
  identificationNumber: string;
  dateOfBirth: string;
  password: string;
  acceptTerms: boolean;
  termsVersion: string;
  privacyVersion: string;
}

export interface LegalDocument {
  key: string;
  title: string;
  version: string;
  effectiveDate: string;
  content: string;
}

// ---------- Catálogo ----------

export interface VehicleSearchFilter {
  query?: string;
  province?: string;
  city?: string;
  category?: VehicleCategory;
  transmission?: TransmissionType;
  fuelType?: FuelType;
  minSeats?: number;
  minPrice?: number;
  maxPrice?: number;
  startDate?: string;
  endDate?: string;
  instantBookOnly?: boolean;
  deliveryOnly?: boolean;
  airportDeliveryOnly?: boolean;
  rideshareOnly?: boolean;
  sort?: VehicleSortOption;
  page?: number;
  pageSize?: number;
}

export interface VehicleCard {
  id: number;
  brand: string;
  model: string;
  year: number;
  category: VehicleCategory;
  transmission: TransmissionType;
  fuelType: FuelType;
  seats: number;
  dailyRate: number;
  province: string | null;
  city: string | null;
  coverPhoto: string | null;
  averageRating: number | null;
  reviewCount: number;
  providerType: ProviderType;
  providerDisplayName: string;
  instantBook: boolean;
  offersDelivery: boolean;
  dailyDistanceLimitKm: number | null;
  weeklyDiscountPercent: number;
  monthlyDiscountPercent: number;
  rideshareAllowed: boolean;
  airportDelivery: boolean;
}

export interface VehicleBookingSettings {
  instantBook: boolean;
  weeklyDiscountPercent: number;
  monthlyDiscountPercent: number;
  dailyDistanceLimitKm: number | null;
  extraKmPrice: number | null;
  minTripDays: number;
  maxTripDays: number;
  advanceNoticeHours: number;
  offersDelivery: boolean;
  deliveryFee: number | null;
  deliveryNotes: string | null;
  smokingAllowed: boolean;
  petsAllowed: boolean;
  rideshareAllowed: boolean;
  airportDelivery: boolean;
}

export interface VehiclePhoto {
  id: number;
  fileReference: string;
  sortOrder: number;
}

export interface VehicleDetail {
  id: number;
  brand: string;
  model: string;
  year: number;
  color: string;
  category: VehicleCategory;
  transmission: TransmissionType;
  fuelType: FuelType;
  seats: number;
  mileage: number;
  dailyRate: number;
  estimatedCommercialValue: number;
  description: string | null;
  province: string | null;
  city: string | null;
  status: VehicleStatus;
  photos: VehiclePhoto[];
  averageRating: number | null;
  reviewCount: number;
  providerId: number;
  providerType: ProviderType;
  providerDisplayName: string;
  providerVerified: boolean;
  providerSince: string;
  providerUserId: number | null;
  settings: VehicleBookingSettings;
  hostCompletedTrips: number;
}

export interface BusyRange {
  startDate: string;
  endDate: string;
}

export interface Review {
  id: number;
  reservationId: number;
  vehicleId: number;
  renterDisplayName: string;
  rating: number;
  comment: string | null;
  createdAt: string;
}

export interface PriceQuote {
  days: number;
  dailyRate: number;
  subtotal: number;
  discountPercent: number;
  discount: number;
  deliveryFee: number;
  total: number;
  includedKm: number | null;
}

export interface QuoteResponse {
  price: PriceQuote;
  estimatedDeposit: number;
  available: boolean;
  unavailableReason: string | null;
  instantBook: boolean;
  freeCancellationUntil: string;
}

// ---------- Reservas ----------

export interface ContactInfo {
  name: string;
  phoneNumber: string | null;
  email: string | null;
}

export interface GuestReputation {
  averageRating: number | null;
  reviewCount: number;
  completedTrips: number;
}

export interface SecurityDeposit {
  id: number;
  reservationId: number;
  calculatedAmount: number;
  heldAmount: number;
  retainedAmount: number;
  status: SecurityDepositStatus;
  paymentProviderReference: string | null;
  notes: string | null;
  createdAt: string;
  heldAt: string | null;
  releasedAt: string | null;
}

export interface InspectionEvidence {
  id: number;
  vehicleInspectionId: number;
  fileReference: string;
  evidenceType: EvidenceType;
  description: string | null;
  registeredAt: string;
}

export interface VehicleInspection {
  id: number;
  reservationId: number;
  type: InspectionType;
  mileage: number;
  fuelLevelPercentage: number;
  observations: string | null;
  inspectedAt: string;
  evidences: InspectionEvidence[];
}

export interface DamageClaim {
  id: number;
  reservationId: number;
  vehicleInspectionId: number | null;
  description: string;
  claimedAmount: number;
  status: DamageClaimStatus;
  resolutionNotes: string | null;
  createdAt: string;
  resolvedAt: string | null;
}

export interface ReservationPrice {
  subtotal: number;
  discount: number;
  deliveryFee: number;
  total: number;
  includedKm: number | null;
  extraKmPrice: number | null;
  extraKilometers: number;
  extraKmCharge: number;
}

export type ReservationAction =
  | 'cancel'
  | 'addEvidence'
  | 'review'
  | 'accept'
  | 'decline'
  | 'registerDeposit'
  | 'deliveryInspection'
  | 'start'
  | 'returnInspection'
  | 'complete'
  | 'claim'
  | 'releaseDeposit'
  | 'message';

export interface ReservationView {
  id: number;
  role: ReservationRole;
  status: ReservationStatus;
  startDate: string;
  endDate: string;
  rentalDays: number;
  dailyRate: number;
  price: ReservationPrice;
  cancellationReason: string | null;
  cancelledBy: ReservationParty | null;
  cancelledAt: string | null;
  lateCancellation: boolean;
  freeCancellationNow: boolean;
  instantBooked: boolean;
  createdAt: string;
  confirmedAt: string | null;
  startedAt: string | null;
  completedAt: string | null;
  vehicleId: number;
  vehicleTitle: string;
  licensePlate: string | null;
  coverPhoto: string | null;
  province: string | null;
  city: string | null;
  pickupAddress: string | null;
  deliveryRequested: boolean;
  deliveryAddress: string | null;
  renter: ContactInfo;
  renterReputation: GuestReputation | null;
  host: ContactInfo;
  deposit: SecurityDeposit | null;
  inspections: VehicleInspection[];
  damageClaims: DamageClaim[];
  guestReview: Review | null;
  hostReview: Review | null;
  availableActions: ReservationAction[];
}

export interface ReservationSummary {
  id: number;
  vehicleId: number;
  vehicleTitle: string;
  coverPhoto: string | null;
  city: string | null;
  startDate: string;
  endDate: string;
  rentalDays: number;
  totalPrice: number;
  status: ReservationStatus;
  depositStatus: SecurityDepositStatus | null;
  counterpartName: string;
  hasMyReview: boolean;
  createdAt: string;
}

export interface CreateReservationRequest {
  vehicleId: number;
  startDate: string;
  endDate: string;
  delivery: boolean;
  deliveryAddress?: string | null;
}

export interface ChatMessage {
  id: number;
  reservationId: number;
  senderId: number;
  senderName: string;
  body: string;
  sentAt: string;
  readAt: string | null;
}

export interface AppNotification {
  id: number;
  title: string;
  body: string;
  link: string | null;
  createdAt: string;
  readAt: string | null;
}

export interface InboxSummary {
  unreadNotifications: number;
  unreadMessages: number;
}

// ---------- Anfitrión ----------

export interface VehicleEditable {
  brand: string;
  model: string;
  year: number;
  color: string;
  transmission: TransmissionType;
  fuelType: FuelType;
  category: VehicleCategory;
  mileage: number;
  dailyRate: number;
  estimatedCommercialValue: number;
  description: string | null;
  seats: number;
  province: string | null;
  city: string | null;
  pickupAddress: string | null;
  instantBook: boolean;
  weeklyDiscountPercent: number;
  monthlyDiscountPercent: number;
  dailyDistanceLimitKm: number | null;
  extraKmPrice: number | null;
  minTripDays: number;
  maxTripDays: number;
  advanceNoticeHours: number;
  offersDelivery: boolean;
  deliveryFee: number | null;
  deliveryNotes: string | null;
  smokingAllowed: boolean;
  petsAllowed: boolean;
  rideshareAllowed: boolean;
  airportDelivery: boolean;
}

export interface VehicleCreateRequest extends VehicleEditable {
  licensePlate: string;
}

export interface HostVehicle {
  id: number;
  providerId: number;
  providerType: ProviderType;
  brand: string;
  model: string;
  year: number;
  licensePlate: string;
  color: string;
  transmission: TransmissionType;
  fuelType: FuelType;
  category: VehicleCategory;
  mileage: number;
  dailyRate: number;
  estimatedCommercialValue: number;
  description: string | null;
  status: VehicleStatus;
  createdAt: string;
  seats: number;
  province: string | null;
  city: string | null;
  pickupAddress: string | null;
  coverPhoto: string | null;
  photoCount: number;
  settings: VehicleBookingSettings | null;
}

export interface VehicleDocument {
  id: number;
  vehicleId: number;
  documentType: DocumentType;
  documentNumber: string | null;
  expirationDate: string;
  fileReference: string | null;
  validationStatus: VerificationStatus;
  validationNotes: string | null;
  isExpired: boolean;
}

export interface AvailabilityBlock {
  id: number;
  vehicleId: number;
  startDate: string;
  endDate: string;
  isAvailable: boolean;
  notes: string | null;
}

export interface HostEarnings {
  totalEarned: number;
  earnedThisMonth: number;
  upcoming: number;
  completedTrips: number;
}

export interface HostAgendaItem {
  reservationId: number;
  vehicleTitle: string;
  renterName: string;
  time: string;
  kind: 'pickup' | 'return' | string;
  status: ReservationStatus;
}

export interface HostDashboard {
  totalVehicles: number;
  publishedVehicles: number;
  draftVehicles: number;
  pendingRequests: number;
  upcomingTrips: number;
  activeTrips: number;
  occupancyNext30Days: number;
  averageRating: number | null;
  reviewCount: number;
  earnings: HostEarnings;
  agenda: HostAgendaItem[];
}

export interface FleetCalendarEntry {
  startDate: string;
  endDate: string;
  kind: string;
  reservationId: number | null;
  availabilityId: number | null;
  label: string | null;
}

export interface FleetCalendarRow {
  vehicleId: number;
  vehicleTitle: string;
  licensePlate: string;
  status: VehicleStatus;
  entries: FleetCalendarEntry[];
}

export interface Company {
  id: number;
  tradeName: string;
  rnc: string;
  commercialRegistry: string;
  contactEmail: string;
  contactPhone: string;
  address: string;
  verificationStatus: VerificationStatus;
  providerId: number | null;
  createdAt: string;
}

export interface CompanyCreateRequest {
  tradeName: string;
  rnc: string;
  commercialRegistry: string;
  contactEmail: string;
  contactPhone: string;
  address: string;
}

export interface TeamMember {
  userId: number;
  fullName: string;
  email: string;
  isOwner: boolean;
  addedAt: string;
}

// ---------- Administración ----------

export interface AdminStats {
  users: number;
  pendingRenterVerifications: number;
  pendingProviders: number;
  pendingCompanies: number;
  pendingVehicleDocuments: number;
  publishedVehicles: number;
  activeReservations: number;
  pendingReservations: number;
  openDamageClaims: number;
}

export interface RenterVerification {
  userId: number;
  fullName: string;
  email: string;
  phoneNumber: string;
  identificationNumber: string;
  dateOfBirth: string | null;
  driverLicenseNumber: string | null;
  driverLicenseExpiration: string | null;
  identityDocumentFile: string | null;
  driverLicenseFile: string | null;
  submittedAt: string | null;
  status: VerificationStatus;
  notes: string | null;
}

export interface AdminUser {
  id: number;
  fullName: string;
  email: string;
  phoneNumber: string;
  role: UserRole;
  status: UserStatus;
  emailConfirmed: boolean;
  renterVerificationStatus: VerificationStatus;
  providerId: number | null;
  registeredAt: string;
  lastLoginAt: string | null;
}

export interface Provider {
  id: number;
  type: ProviderType;
  verificationStatus: VerificationStatus;
  verifiedAt: string | null;
  userId: number | null;
  userFullName: string | null;
  companyId: number | null;
  companyName: string | null;
  vehicleCount: number;
  createdAt: string;
}

export interface PendingDocument {
  id: number;
  vehicleId: number;
  vehicleTitle: string;
  documentType: DocumentType;
  documentNumber: string | null;
  expirationDate: string;
  fileReference: string | null;
  validationStatus: VerificationStatus;
}

export interface OpenClaim {
  id: number;
  reservationId: number;
  vehicleTitle: string;
  renterName: string;
  description: string;
  claimedAmount: number;
  status: DamageClaimStatus;
  vehicleInspectionId: number | null;
  evidenceCount: number;
  createdAt: string;
}
