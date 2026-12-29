import type * as React from "react"
import { LanguageSwitcher } from "@fyda/i18n"
import { Lock, LogOut } from "lucide-react"
import { useTranslation } from "@fyda/i18n"
import { Button } from "./button"
import { Separator } from "./separator"
import {
  Sidebar,
  SidebarContent,
  SidebarFooter,
  SidebarGroup,
  SidebarGroupContent,
  SidebarGroupLabel,
  SidebarHeader,
  SidebarInset,
  SidebarMenu,
  SidebarMenuButton,
  SidebarMenuItem,
  SidebarProvider,
  SidebarTrigger,
  useSidebar,
} from "./sidebar"
import { TooltipProvider } from "./tooltip"

export interface AppShellNavItem {
  title: string
  isActive?: boolean
  node: React.ReactNode
}

export interface AppShellNavSection {
  id?: string
  label: string
  items: AppShellNavItem[]
}

export interface AppShellUser {
  name: string
  detail?: string
}

export interface AppShellProps {
  appName: string
  appTagline?: string
  title?: string
  subtitle?: string
  navItems?: AppShellNavItem[]
  navSections?: AppShellNavSection[]
  children: React.ReactNode
  topBarActions?: React.ReactNode
  languageSwitcher?: React.ReactNode
  navItemClassName?: string
  user?: AppShellUser
  onSignOut?: () => void
  onLock?: () => void
  homeHref?: string
  defaultOpen?: boolean
}

function initials(name: string) {
  return name
    .split(/\s+/)
    .filter(Boolean)
    .slice(0, 2)
    .map((part) => part[0]?.toUpperCase() ?? "")
    .join("")
}

function AppShellInner({
  appName,
  appTagline,
  title,
  subtitle,
  navItems = [],
  navSections,
  children,
  topBarActions,
  languageSwitcher,
  navItemClassName,
  user,
  onSignOut,
  onLock,
  homeHref = "/",
}: Omit<AppShellProps, "defaultOpen">) {
  const { t } = useTranslation()
  const { setOpenMobile } = useSidebar()

  return (
    <>
      <Sidebar collapsible="icon">
        <SidebarHeader>
          <SidebarMenu>
            <SidebarMenuItem>
              <SidebarMenuButton size="lg" asChild tooltip={appName}>
                <a href={homeHref}>
                  <div className="flex aspect-square size-8 shrink-0 items-center justify-center overflow-hidden rounded-lg bg-white shadow-sm ring-1 ring-black/5">
                    <img
                      src="/logo-icon.png"
                      alt=""
                      className="size-7 object-contain"
                    />
                  </div>
                  <div className="grid flex-1 text-left text-sm leading-tight">
                    <span className="truncate font-semibold">{appName}</span>
                    {appTagline ? (
                      <span className="truncate text-xs text-sidebar-foreground/70">
                        {appTagline}
                      </span>
                    ) : null}
                  </div>
                </a>
              </SidebarMenuButton>
            </SidebarMenuItem>
          </SidebarMenu>
        </SidebarHeader>
        <SidebarContent onClick={() => setOpenMobile(false)}>
          {navSections && navSections.length > 0 ? (
            navSections.map((section, sectionIndex) => (
              <SidebarGroup key={section.id ?? `${section.label}-${sectionIndex}`}>
                <SidebarGroupLabel>{section.label}</SidebarGroupLabel>
                <SidebarGroupContent>
                  <SidebarMenu>
                    {section.items.map((item) => (
                      <SidebarMenuItem key={item.title}>
                        <SidebarMenuButton
                          asChild
                          isActive={item.isActive}
                          tooltip={item.title}
                          className={navItemClassName}
                        >
                          {item.node}
                        </SidebarMenuButton>
                      </SidebarMenuItem>
                    ))}
                  </SidebarMenu>
                </SidebarGroupContent>
              </SidebarGroup>
            ))
          ) : (
            <SidebarGroup>
              <SidebarGroupLabel>{t("shell.navigation")}</SidebarGroupLabel>
              <SidebarGroupContent>
                <SidebarMenu>
                  {navItems.map((item) => (
                    <SidebarMenuItem key={item.title}>
                      <SidebarMenuButton
                        asChild
                        isActive={item.isActive}
                        tooltip={item.title}
                        className={navItemClassName}
                      >
                        {item.node}
                      </SidebarMenuButton>
                    </SidebarMenuItem>
                  ))}
                </SidebarMenu>
              </SidebarGroupContent>
            </SidebarGroup>
          )}
        </SidebarContent>
        {user ? (
          <SidebarFooter>
            <div className="flex items-center gap-2 rounded-md border bg-background/60 p-2 group-data-[collapsible=icon]:justify-center group-data-[collapsible=icon]:border-0 group-data-[collapsible=icon]:p-0">
              <div className="flex size-8 shrink-0 items-center justify-center rounded-full bg-muted text-xs font-medium">
                {initials(user.name)}
              </div>
              <div className="grid min-w-0 flex-1 text-left text-xs leading-tight group-data-[collapsible=icon]:hidden">
                <span className="truncate font-medium">{user.name}</span>
                {user.detail ? (
                  <span className="truncate text-sidebar-foreground/70">
                    {user.detail}
                  </span>
                ) : null}
              </div>
            </div>
          </SidebarFooter>
        ) : null}
      </Sidebar>
      <SidebarInset>
        <header className="flex h-14 shrink-0 items-center gap-3 border-b px-4">
          <SidebarTrigger />
          <Separator orientation="vertical" className="h-4" />
          <div className="grid min-w-0 leading-tight">
            <span className="truncate text-sm font-medium">
              {title ?? appName}
            </span>
            {subtitle ? (
              <span className="truncate text-xs text-muted-foreground">
                {subtitle}
              </span>
            ) : null}
          </div>
          <div className="ml-auto flex items-center gap-2">
            {topBarActions}
            {languageSwitcher ?? <LanguageSwitcher />}
            {user ? (
              <div className="hidden text-right text-xs leading-tight sm:grid">
                <span className="font-medium">{user.name}</span>
                {user.detail ? (
                  <span className="text-muted-foreground">{user.detail}</span>
                ) : null}
              </div>
            ) : null}
            {onLock ? (
              <Button
                type="button"
                variant="ghost"
                size="sm"
                onClick={onLock}
                aria-label="Lock screen"
                title="Lock screen"
              >
                <Lock className="size-4" />
              </Button>
            ) : null}
            {onSignOut ? (
              <Button
                type="button"
                variant="ghost"
                size="sm"
                onClick={onSignOut}
              >
                <LogOut className="size-4" />
                <span className="hidden sm:inline">{t("shell.signOut")}</span>
                <span className="sr-only sm:hidden">{t("shell.signOut")}</span>
              </Button>
            ) : null}
          </div>
        </header>
        <div className="flex flex-1 flex-col gap-6 p-4 md:p-6">{children}</div>
      </SidebarInset>
    </>
  )
}

export function AppShell({ defaultOpen, ...props }: AppShellProps) {
  return (
    <TooltipProvider>
      <SidebarProvider defaultOpen={defaultOpen}>
        <AppShellInner {...props} />
      </SidebarProvider>
    </TooltipProvider>
  )
}
