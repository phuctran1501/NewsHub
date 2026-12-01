import { Megaphone } from 'lucide-react'
import { useState } from 'react'
import { Outlet, useLocation } from 'react-router-dom'
import { Button } from '@/components/common/Button'
import { ROUTES } from '@/routes/paths'
import { SystemBroadcastModal } from './SystemBroadcastModal'

function getAdminPageMeta(pathname: string): { title: string; description: string } {
  if (pathname.startsWith(ROUTES.CMS.ADMIN_CATEGORIES)) {
    return {
      title: 'Quản lý Chuyên mục Tin tức',
      description: 'Tạo mới, chỉnh sửa và tổ chức danh mục chuyên mục trên toàn hệ thống NewsHub.',
    }
  }
  if (pathname.startsWith(ROUTES.CMS.ADMIN_COMPANIES)) {
    return {
      title: 'Phê duyệt Hồ sơ Tòa soạn',
      description: 'Thẩm định pháp lý và cấp phép hoạt động cho các tòa soạn mới đăng ký.',
    }
  }
  if (pathname.startsWith(ROUTES.CMS.ADMIN_USERS)) {
    return {
      title: 'Quản lý Người dùng & Can thiệp Khẩn cấp',
      description: 'Tra cứu tài khoản, khóa/mở khóa và chỉ định Chủ sở hữu thay thế khi cần thiết.',
    }
  }
  if (pathname.startsWith(ROUTES.CMS.ADMIN_CONTACTS)) {
    return {
      title: 'Hộp thư Liên hệ Người dùng',
      description: 'Tiếp nhận thắc mắc, yêu cầu hỗ trợ tài khoản và phản hồi trực tiếp tới người dùng.',
    }
  }
  if (pathname.startsWith(ROUTES.CMS.ADMIN_REPORTS)) {
    return {
      title: 'Kiểm duyệt Báo cáo Vi phạm',
      description: 'Xem xét phản ánh từ độc giả, gỡ bài viết vi phạm và giữ sạch không gian tin tức.',
    }
  }
  return {
    title: 'Tổng quan Hệ thống',
    description: 'Theo dõi 6 chỉ số vận hành cốt lõi và hiệu suất nội dung toàn hệ sinh thái NewsHub.',
  }
}

export function AdminPortalLayout() {
  const location = useLocation()
  const [isBroadcastOpen, setIsBroadcastOpen] = useState(false)
  const { title, description } = getAdminPageMeta(location.pathname)

  return (
    <div className="space-y-6">
      <div className="flex flex-col gap-4 border-b border-neutral-border dark:border-dark-border pb-5 sm:flex-row sm:items-center sm:justify-between">
        <div>
          <h1 className="text-2xl font-bold tracking-tight text-neutral-text-main dark:text-dark-text-main">
            {title}
          </h1>
          <p className="mt-1 text-sm text-neutral-text-muted dark:text-dark-text-muted">
            {description}
          </p>
        </div>

        <Button
          type="button"
          variant="primary"
          size="sm"
          onClick={() => setIsBroadcastOpen(true)}
          className="self-start sm:self-auto"
        >
          <Megaphone size={15} strokeWidth={1.75} />
          <span>Phát sóng khẩn cấp</span>
        </Button>
      </div>

      <Outlet />

      <SystemBroadcastModal open={isBroadcastOpen} onOpenChange={setIsBroadcastOpen} />
    </div>
  )
}
