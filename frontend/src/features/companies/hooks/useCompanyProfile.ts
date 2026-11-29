import { useQuery } from '@tanstack/react-query'
import { queryKeys } from '@/lib/queryKeys'
import { companyService } from '@/services/companyService'

export function usePublicCompanyProfile(idOrCode: string | undefined) {
  return useQuery({
    queryKey: queryKeys.companies.publicProfile(idOrCode ?? ''),
    queryFn: ({ signal }) => companyService.getPublicCompanyProfile(idOrCode!, signal),
    enabled: Boolean(idOrCode),
    staleTime: 5 * 60 * 1000,
    retry: 1,
  })
}
