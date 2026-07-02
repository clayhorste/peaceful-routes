import { ApolloClient, HttpLink, InMemoryCache } from '@apollo/client';
import { RemoveTypenameFromVariablesLink } from '@apollo/client/link/remove-typename';

const graphqlUri = import.meta.env.VITE_GRAPHQL_URL ?? '/api/graphql';

const httpLink = new HttpLink({ uri: graphqlUri });

export const apolloClient = new ApolloClient({
  // Geocode results are cached with __typename; strip it from mutation/query variables.
  link: new RemoveTypenameFromVariablesLink().concat(httpLink),
  cache: new InMemoryCache(),
});
