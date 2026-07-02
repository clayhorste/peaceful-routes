import { gql } from '@apollo/client';

export const GEOCODE_SEARCH = gql`
  query GeocodeSearch($query: String!, $limit: Int = 5) {
    geocodeSearch(query: $query, limit: $limit) {
      label
      city
      state
      location {
        latitude
        longitude
      }
    }
  }
`;

export const PROFILES = gql`
  query Profiles {
    profiles {
      id
      name
      description
    }
  }
`;

export const PEACEFUL_ROUTE = gql`
  query PeacefulRoute($input: RouteInput!) {
    peacefulRoute(input: $input) {
      id
      geometry {
        type
        coordinates
      }
      metrics {
        distanceKm
        durationMin
        freewayPercent
        ruralPercent
        urbanSurfacePercent
        stopGoProxyPercent
      }
      maneuvers {
        instruction
        distanceM
        timeSec
      }
      deepLinks {
        appleMaps
        googleMaps
      }
    }
  }
`;

export const ROUTE_COMPARISON = gql`
  query RouteComparison($input: RouteInput!) {
    routeComparison(input: $input) {
      peaceful {
        id
        geometry {
          coordinates
        }
        maneuvers {
          instruction
          distanceM
          timeSec
        }
        metrics {
          distanceKm
          durationMin
          freewayPercent
          ruralPercent
        }
        deepLinks {
          appleMaps
          googleMaps
        }
      }
      fastest {
        id
        geometry {
          coordinates
        }
        metrics {
          distanceKm
          durationMin
          freewayPercent
          ruralPercent
        }
      }
      metricsDiff {
        extraDistanceKm
        extraDurationMin
        freewayPercentDelta
        ruralPercentDelta
      }
    }
  }
`;
