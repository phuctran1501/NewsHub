import { useQuery } from '@tanstack/react-query'
import { useAuth } from '@/hooks/useAuth'
import { queryKeys } from '@/lib/queryKeys'
import { companyService } from '@/services/companyService'

export function useMyCompanies() {
  const { isAuthenticated, roleName } = useAuth()
  const isJournalist = isAuthenticated && roleName === 'Journalist'

  return useQuery({
    queryKey: queryKeys.companies.myCompanies(),
    queryFn: ({ signal }) => companyService.getMyCompanies(signal),
    enabled: isJournalist,
    staleTime: 1000 * 60 * 2,
  })
}
