import { ReservationSummary } from '../../core/models';
import { filterByTab } from './trips';

function trip(id: number, status: ReservationSummary['status'], startDate: string): ReservationSummary {
  return {
    id, status, startDate, endDate: startDate, vehicleId: 1, vehicleTitle: 'Toyota', coverPhoto: null, city: null,
    rentalDays: 1, totalPrice: 1000, depositStatus: null, counterpartName: 'Ana', hasMyReview: false, createdAt: startDate,
  };
}

describe('filterByTab', () => {
  const list = [
    trip(1, 'Completed', '2026-01-01T00:00:00Z'),
    trip(2, 'Confirmed', '2026-12-10T00:00:00Z'),
    trip(3, 'Pending', '2026-12-05T00:00:00Z'),
    trip(4, 'Cancelled', '2026-11-01T00:00:00Z'),
    trip(5, 'Active', '2026-12-01T00:00:00Z'),
  ];

  it('próximos: pendientes, confirmados y en curso ordenados por fecha', () => {
    expect(filterByTab(list, 'upcoming').map((t) => t.id)).toEqual([5, 3, 2]);
  });

  it('anteriores y cancelados', () => {
    expect(filterByTab(list, 'past').map((t) => t.id)).toEqual([1]);
    expect(filterByTab(list, 'cancelled').map((t) => t.id)).toEqual([4]);
  });
});
